using Assets.Source.Core;
using Assets.Source.Service;
using Assets.Source.UI.Component.Storage;
using Assets.Source.Utility;
using Contract.DTO.Feature.Game.Response;
using Contract.DTO.Runtime.MetaDomain;
using Contract.Enum.MetaDomain.Item;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Source.UI.Feature.Common
{
    public class StorageView : MonoBehaviour
    {
        #region Attributes
        [Header("Root")]
        [SerializeField] private GameObject canvas;

        [Header("Buttons")]
        [SerializeField] private Button closeButton;
        [Tooltip("Hidden once the storage is fully upgraded")]
        [SerializeField] private Button upgradeButton;

        [Header("References")]
        [SerializeField] private Transform storageContent;
        [SerializeField] private Transform inventoryContent;
        [SerializeField] private StorageItem storageItemPrefab;
        [SerializeField] private TMP_Text slotText;
        [SerializeField] private TMP_Text upgradePriceText;

        private UIService uiService;
        private InventoryService inventoryService;

        private readonly List<StorageItem> storageItems = new();
        private readonly List<StorageItem> inventoryItems = new();
        private bool isLoaded;
        private bool isInteractable = true;
        #endregion

        #region Properties
        #endregion

        #region Methods
        public void Awake()
        {
            uiService = ServiceProvider.Get<UIService>();
            inventoryService = ServiceProvider.Get<InventoryService>();

            // Services
            uiService.OnStorageRequested += Open;
            uiService.OnCloseAllPopupsRequested += Close;
            uiService.OnGlobalInteractableChanged += SetInteractable;
            inventoryService.OnChanged += RenderInventory;

            // Buttons
            closeButton.onClick.AddListener(Close);
            upgradeButton.onClick.AddListener(Upgrade);

            canvas.SetActive(false);
        }

        private void OnDestroy()
        {
            // Services
            uiService.OnStorageRequested -= Open;
            uiService.OnCloseAllPopupsRequested -= Close;
            uiService.OnGlobalInteractableChanged -= SetInteractable;
            inventoryService.OnChanged -= RenderInventory;

            // Buttons
            closeButton.onClick.RemoveAllListeners();
            upgradeButton.onClick.RemoveAllListeners();
        }

        public void Open()
        {
            isLoaded = false;
            slotText.text = string.Empty;
            upgradePriceText.text = string.Empty;
            canvas.SetActive(true);
            RenderInventory();
            UpdateInteractable();
            Send(StorageAction.View);
        }

        public void Close()
        {
            canvas.SetActive(false);
            Clear(storageItems);
            Clear(inventoryItems);
        }

        private void SetInteractable(
            bool interactable)
        {
            isInteractable = interactable;
            UpdateInteractable();
        }

        // Nothing but closing works until the storage has loaded
        private void UpdateInteractable()
        {
            closeButton.interactable = isInteractable;
            upgradeButton.interactable = isInteractable && isLoaded;

            foreach (StorageItem item in storageItems.Concat(inventoryItems))
                item.SetInteractable(isInteractable && isLoaded);
        }

        private void Upgrade()
        {
            Send(StorageAction.Upgrade);
        }

        private void Deposit(
            string itemInstanceId)
        {
            Send(StorageAction.Deposit, itemInstanceId);
        }

        private void Withdraw(
            string itemInstanceId)
        {
            Send(StorageAction.Withdraw, itemInstanceId);
        }

        private void Send(
            StorageAction action,
            string itemInstanceId = null)
        {
            AsyncHelper.Run(uiService, async () =>
            {
                var storage = await inventoryService.UseStorage(action, itemInstanceId);

                // Drop the response when the view was closed mid-request
                if (canvas.activeSelf && storage != null)
                    RenderStorage(storage);
            });
        }

        private void RenderStorage(
            StorageDTO storage)
        {
            isLoaded = true;
            slotText.text = $"{storage.Items.Count} / {storage.SlotCount}";
            upgradeButton.gameObject.SetActive(storage.UpgradePrice.HasValue);
            upgradePriceText.text = storage.UpgradePrice?.ToString("N0") ?? string.Empty;

            Clear(storageItems);
            foreach (ItemInstanceDTO item in storage.Items)
            {
                StorageItem view = Instantiate(storageItemPrefab, storageContent);
                view.Render(item, Withdraw);
                storageItems.Add(view);
            }

            UpdateInteractable();
        }

        private void RenderInventory()
        {
            if (!canvas.activeSelf)
                return;

            Clear(inventoryItems);

            // Equipped items have to be taken off before they can be stored
            foreach (ItemInstanceDTO item in inventoryService.IndexedInventory.Where(x => x != null && !x.EquippedSlot.HasValue))
            {
                StorageItem view = Instantiate(storageItemPrefab, inventoryContent);
                view.Render(item, Deposit);
                inventoryItems.Add(view);
            }

            UpdateInteractable();
        }

        private static void Clear(
            List<StorageItem> items)
        {
            foreach (StorageItem item in items)
                if (item != null)
                    Destroy(item.gameObject);

            items.Clear();
        }
        #endregion
    }
}
