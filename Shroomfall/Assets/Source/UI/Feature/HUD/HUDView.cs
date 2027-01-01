using Assets.Source.Core;
using Assets.Source.Service;
using Assets.Source.UI.Component.QuestProgress;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Source.UI.Feature.HUD
{
    public class HUDView : MonoBehaviour
    {
        #region Attributes
        [Header("Canvas")]
        [SerializeField] private GameObject canvas;

        [Header("Buttons")]
        [SerializeField] private Button closeButton;
        [SerializeField] private Button customizeButton;
        [SerializeField] private Button inventoryViewButton;
        [SerializeField] private Button characteristicButton;
        [SerializeField] private Button craftingButton;
        [SerializeField] private Button settingButton;
        [SerializeField] private Button questButton;
        [SerializeField] private Button reportButton;
        [SerializeField] private Button currencyShopButton;
        [SerializeField] private Button dailyRewardButton;
        [SerializeField] private Button chatButton;
        [SerializeField] private Button notificationButton;
        [SerializeField] private Button galleryButton;

        [Header("Views")]
        [SerializeField] private CustomizeView customizeView;
        [SerializeField] private InventoryView inventoryView;
        [SerializeField] private CharacteristicView characteristicView;
        [SerializeField] private CraftingView craftingView;

        [Header("Backgrounds")]
        [SerializeField] private GameObject tabBackground;

        [Header("Quest Update Notify")]
        [SerializeField] private MushroomParticle mushroomParticlePrefab;
        [Tooltip("Parent the particles spawn under; put it above the HUD so they draw on top.")]
        [SerializeField] private RectTransform particleRoot;
        [SerializeField] private int particleBurstCount = 30;
        [SerializeField] private GameObject questUpdateIndicator;

        private UIService uiService;
        private PlayerService playerService;

        private IHUDView currentView;
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void Awake()
        {
            uiService = ServiceProvider.Get<UIService>();
            playerService = ServiceProvider.Get<PlayerService>();

            questUpdateIndicator.SetActive(false);

            // UI Service
            uiService.OnUIStateChanged += OnUIStateChanged;
            uiService.OnGlobalInteractableChanged += SetInteractable;
            uiService.OnBackpackToggle += ToggleBackpack;
            uiService.OnQuestRequested += ClearQuestUpdate;

            // Player Service
            playerService.OnQuestProgressSync += OnQuestProgressSync;

            // Buttons
            closeButton.onClick.AddListener(() => uiService.ToggleBackpack());
            customizeButton.onClick.AddListener(() => Open(customizeView, customizeButton));
            inventoryViewButton.onClick.AddListener(() => Open(inventoryView, inventoryViewButton));
            characteristicButton.onClick.AddListener(() => Open(characteristicView, characteristicButton));
            craftingButton.onClick.AddListener(() => Open(craftingView, craftingButton));
            settingButton.onClick.AddListener(() => uiService.ShowSetting());
            questButton.onClick.AddListener(() => uiService.ShowQuest());
            reportButton.onClick.AddListener(() => uiService.ShowReport());
            currencyShopButton.onClick.AddListener(() => uiService.ShowCurrencyShop());
            if (dailyRewardButton != null) // not in the scene yet
                dailyRewardButton.onClick.AddListener(() => uiService.ShowDailyReward());
            chatButton.onClick.AddListener(() => uiService.ShowChat());
            notificationButton.onClick.AddListener(() => uiService.ShowNotification());
            galleryButton.onClick.AddListener(() => uiService.ShowGallery());
        }

        private void OnDestroy()
        {
            // UI Service
            uiService.OnUIStateChanged -= OnUIStateChanged;
            uiService.OnGlobalInteractableChanged -= SetInteractable;
            uiService.OnBackpackToggle -= ToggleBackpack;
            uiService.OnQuestRequested -= ClearQuestUpdate;

            // Player Service
            playerService.OnQuestProgressSync -= OnQuestProgressSync;

            // Buttons
            closeButton.onClick.RemoveAllListeners();
            customizeButton.onClick.RemoveAllListeners();
            inventoryViewButton.onClick.RemoveAllListeners();
            characteristicButton.onClick.RemoveAllListeners();
            craftingButton.onClick.RemoveAllListeners();
            settingButton.onClick.RemoveAllListeners();
            questButton.onClick.RemoveAllListeners();
            reportButton.onClick.RemoveAllListeners();
            currencyShopButton.onClick.RemoveAllListeners();
            if (dailyRewardButton != null)
                dailyRewardButton.onClick.RemoveAllListeners();
            chatButton.onClick.RemoveAllListeners();
            notificationButton.onClick.RemoveAllListeners();
            galleryButton.onClick.RemoveAllListeners();
        }

        private void OnUIStateChanged(
            UIService service)
        {
            bool visible = service.ShowHUD;
            canvas.SetActive(visible);

            if (!visible)
                return;

            // Opened once so the slots render their items, then the backpack starts closed
            Open(inventoryView, inventoryViewButton);
            Close();
        }

        private void SetInteractable(
            bool interactable)
        {
            closeButton.interactable = interactable;
            customizeButton.interactable = interactable;
            inventoryViewButton.interactable = interactable;
            characteristicButton.interactable = interactable;
            craftingButton.interactable = interactable;
        }

        // Server progress changed: burst from the quest button and keep a dot until the quest view opens
        private void OnQuestProgressSync(
            bool fromServer)
        {
            if (!fromServer)
                return;

            MushroomParticle.Burst(mushroomParticlePrefab, particleRoot, questButton.transform.position, particleBurstCount);
            questUpdateIndicator.SetActive(true);
        }

        private void ClearQuestUpdate()
        {
            questUpdateIndicator.SetActive(false);
        }

        private void ToggleBackpack()
        {
            if (uiService.IsBackpackOpen)
                Open(inventoryView, inventoryViewButton);
            else
                Close();
        }

        private void Close()
        {
            currentView?.Hide();
            currentView = null;

            customizeButton.interactable = true;
            inventoryViewButton.interactable = true;
            characteristicButton.interactable = true;
            craftingButton.interactable = true;

            tabBackground.SetActive(false);

            SetButtonsVisible(false);
        }

        private void Open(
            IHUDView view,
            Button activeButton)
        {
            Close();

            currentView = view;
            currentView.Show();

            tabBackground.SetActive(true);

            UpdateButtons(activeButton);
            SetButtonsVisible(true);
        }

        private void UpdateButtons(
            Button activeButton)
        {
            customizeButton.interactable = customizeButton != activeButton;
            inventoryViewButton.interactable = inventoryViewButton != activeButton;
            characteristicButton.interactable = characteristicButton != activeButton;
            craftingButton.interactable = craftingButton != activeButton;
        }

        private void SetButtonsVisible(
            bool visible)
        {
            closeButton.gameObject.SetActive(visible);
            customizeButton.gameObject.SetActive(visible);
            inventoryViewButton.gameObject.SetActive(visible);
            characteristicButton.gameObject.SetActive(visible);
            craftingButton.gameObject.SetActive(visible);
        }
        #endregion
    }
}