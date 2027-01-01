using Assets.Source.Core;
using Assets.Source.Data;
using Assets.Source.Service;
using Assets.Source.UI.Component.Quest;
using Contract;
using Contract.DTO.Runtime.EntityDomain.Component;
using Contract.DTO.Runtime.MetaDomain;
using Contract.Enum.EntityDomain;
using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Source.UI.Component.QuestProgress
{
    public class QuestProgressItem : MonoBehaviour
    {
        #region Attributes
        [Header("References")]
        [SerializeField] private Image typeIcon;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text expireText;

        [Header("Rewards")]
        [SerializeField] private Transform rewardContent;
        [SerializeField] private QuestItemReward rewardPrefab;

        [Header("Timer")]
        [SerializeField] private Image timerBar;

        [Header("Data")]
        [SerializeField] private QuestTypeCatalogSO questTypeCatalog;

        [Header("Progress")]
        [SerializeField] private Image progressBar;
        [SerializeField] private TMP_Text progressText;

        [Header("Buttons")]
        [SerializeField] private UnityEngine.UI.Button claimButton;

        private LocalizeService localizeService;
        private InventoryService inventoryService;
        private GameService gameService;
        private QuestInstanceDTO quest;
        private QuestProgressEntryDTO entry;
        private DateTime createdAtUtc;
        private DateTime expiredAtUtc;
        private Action onClaim;
        private readonly List<QuestItemReward> rewards = new();
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void Awake()
        {
            localizeService = ServiceProvider.Get<LocalizeService>();
            inventoryService = ServiceProvider.Get<InventoryService>();
            gameService = ServiceProvider.Get<GameService>();

            // Services
            localizeService.OnLocaleChanged += RenderDescription;
            inventoryService.OnChanged += RenderProgress;

            // Buttons
            claimButton.onClick.AddListener(() => onClaim?.Invoke());
        }

        private void OnDestroy()
        {
            // Services
            localizeService.OnLocaleChanged -= RenderDescription;
            inventoryService.OnChanged -= RenderProgress;

            // Buttons
            claimButton.onClick.RemoveAllListeners();

            QuestItemReward.Clear(rewards);
        }

        private void Update()
        {
            if (quest != null && entry?.Status == QuestProgressStatus.InProgress)
                RenderTimer();
        }

        public void Render(
            QuestProgressEntryDTO entry,
            QuestInstanceDTO quest,
            Action onClaim)
        {
            this.entry = entry;
            this.quest = quest;
            this.onClaim = onClaim;

            claimButton.interactable = true;

            createdAtUtc = QuestItem.ToUtc(quest.CreatedAt);
            expiredAtUtc = QuestItem.ToUtc(quest.ExpiredAt);

            typeIcon.sprite = questTypeCatalog.Get(quest.Type);
            expireText.text = expiredAtUtc.ToLocalTime().ToString("dd/MM/yyyy HH:mm");

            RenderDescription();
            RenderTimer();
            RenderProgress();
            QuestItemReward.RenderAll(quest.QuestRewardConfig, rewardPrefab, rewardContent, rewards);
        }

        public void SetClaimInteractable(
            bool interactable)
        {
            claimButton.interactable = interactable;
        }

        private void RenderDescription()
        {
            if (quest == null)
                return;

            descriptionText.text = QuestItem.GetDescription(quest, localizeService.CurrentLocale);
        }

        private void RenderTimer()
        {
            DateTime now = DateTime.UtcNow;
            TimeSpan remaining = expiredAtUtc - now;
            if (remaining < TimeSpan.Zero)
                remaining = TimeSpan.Zero;

            // Bar drains as the quest approaches expiry
            double total = (expiredAtUtc - createdAtUtc).TotalSeconds;
            timerBar.fillAmount = total <= 0
                ? 0f
                : Mathf.Clamp01((float)(remaining.TotalSeconds / total));
        }

        private void RenderProgress()
        {
            if (entry == null || quest == null)
                return;

            var identification = entry.IdentificationProgress;
            var expedition = entry.ExpeditionProgress;
            var deliveryItems = quest.DeliveryConfig?.Items;
            bool completed = entry.Status == QuestProgressStatus.Completed || entry.Status == QuestProgressStatus.Rewarded;
            bool canDeliver = false;

            if (identification != null)
            {
                progressBar.fillAmount = identification.Percentage / 100f;
                progressText.text = $"{identification.CorrectDefeatCount}/{identification.RequiredDefeatCount}";
            }
            else if (expedition != null)
            {
                progressBar.fillAmount = (float)expedition.ClearedLevelCount / Mathf.Max(1, expedition.RequiredLevelCount);
                progressText.text = $"{expedition.ClearedLevelCount}/{expedition.RequiredLevelCount}";
            }
            else if (deliveryItems != null)
            {
                // Items already handed in have left the inventory
                int required = deliveryItems.Sum(x => x.Quantity);
                int held = completed ? required : deliveryItems.Sum(x => Mathf.Min(x.Quantity, CountHeld(x.ItemDefinitionId)));
                progressBar.fillAmount = (float)held / Mathf.Max(1, required);
                progressText.text = $"{held}/{required}";
                canDeliver = entry.Status == QuestProgressStatus.InProgress
                    && held >= required
                    && gameService.CurrentRoomId == Constraint.DELIVERY_ROOM_DEFINITION_ID;
            }

            claimButton.gameObject.SetActive(entry.Status == QuestProgressStatus.Completed || canDeliver);
        }

        // Equipped items can't be delivered, same rule as the server
        private int CountHeld(
            string itemDefinitionId)
        {
            return inventoryService.IndexedInventory
                .Where(x => x != null && x.DefinitionID == itemDefinitionId && !x.EquippedSlot.HasValue)
                .Sum(x => x.Amount);
        }
        #endregion
    }
}