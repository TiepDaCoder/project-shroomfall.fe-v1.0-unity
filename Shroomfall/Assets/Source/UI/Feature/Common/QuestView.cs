using Assets.Source.Core;
using Assets.Source.Data;
using Assets.Source.Service;
using Assets.Source.UI.Component.Quest;
using Assets.Source.UI.Component.QuestProgress;
using Assets.Source.Utility;
using Contract.DTO.Runtime.EntityDomain.Component;
using Contract.DTO.Runtime.MetaDomain;
using Contract.Enum.EntityDomain;
using Contract.Enum.MetaDomain.Quest;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Assets.Source.UI.Feature.Common
{
    public class QuestView : MonoBehaviour
    {
        #region Attributes
        [Header("Root")]
        [SerializeField] private GameObject canvas;

        [Header("Main Tabs")]
        [SerializeField] private Button questTabButton;
        [SerializeField] private Button progressTabButton;
        [SerializeField] private GameObject questPanel;
        [SerializeField] private GameObject progressPanel;

        [Header("Buttons")]
        [SerializeField] private Button closeButton;
        [SerializeField] private Button identificationTabButton;
        [FormerlySerializedAs("categorizingTabButton")]
        [SerializeField] private Button deliveryTabButton;
        [FormerlySerializedAs("shootingTabButton")]
        [SerializeField] private Button expeditionTabButton;

        [Header("Search")]
        [SerializeField] private TMP_InputField searchField;

        [Header("Quest References")]
        [SerializeField] private Transform content;
        [SerializeField] private QuestItem questItemPrefab;

        [Header("Progress References")]
        [SerializeField] private Transform progressContent;
        [SerializeField] private QuestProgressItem questProgressItemPrefab;

        [Header("Gacha Popup")]
        [SerializeField] private RectTransform gachaPopupRoot;
        [SerializeField] private Image gachaItemIcon;
        [SerializeField] private TMP_Text gachaResultText;
        [SerializeField] private Button gachaCloseButton;
        [SerializeField] private Animator gachaMachineAnimator;
        [SerializeField] private ItemCatalogSO itemCatalog;
        [SerializeField] private float machineFallDuration = 0.5f;
        [SerializeField] private float rollDuration = 3f;
        [SerializeField] private float rollIconInterval = 0.08f;

        private UIService uiService;
        private QuestService questService;
        private PlayerService playerService;
        private LocalizeService localizeService;

        private readonly List<QuestItem> questItems = new();
        private readonly List<QuestProgressItem> progressItems = new();
        private QuestType currentType = QuestType.Identification;
        private bool isProgressTab;
        private bool isInteractable = true;
        private int progressRenderVersion;

        private RectTransform machineRect;
        private Vector2 machineCenter;
        private Coroutine gachaCoroutine;
        #endregion

        #region Properties
        #endregion

        #region Methods
        public void Awake()
        {
            uiService = ServiceProvider.Get<UIService>();
            questService = ServiceProvider.Get<QuestService>();
            playerService = ServiceProvider.Get<PlayerService>();
            localizeService = ServiceProvider.Get<LocalizeService>();

            // Machine lands wherever it is placed in the editor
            machineRect = (RectTransform)gachaMachineAnimator.transform;
            machineCenter = machineRect.anchoredPosition;
            gachaPopupRoot.gameObject.SetActive(false);

            // Services
            uiService.OnQuestRequested += Open;
            uiService.OnCloseAllPopupsRequested += Close;
            uiService.OnGlobalInteractableChanged += SetInteractable;
            playerService.OnQuestProgressSync += OnQuestProgressSync;

            // Buttons
            closeButton.onClick.AddListener(Close);
            questTabButton.onClick.AddListener(() => ShowMainTab(false));
            progressTabButton.onClick.AddListener(() => ShowMainTab(true));
            identificationTabButton.onClick.AddListener(() => ShowTab(QuestType.Identification));
            deliveryTabButton.onClick.AddListener(() => ShowTab(QuestType.Delivery));
            expeditionTabButton.onClick.AddListener(() => ShowTab(QuestType.Expedition));
            gachaCloseButton.onClick.AddListener(CloseGachaPopup);

            // Search on submit/deselect, not per keystroke
            searchField.onEndEdit.AddListener(_ => Fetch());

            canvas.SetActive(false);
        }

        private void OnDestroy()
        {
            // Services
            uiService.OnQuestRequested -= Open;
            uiService.OnCloseAllPopupsRequested -= Close;
            uiService.OnGlobalInteractableChanged -= SetInteractable;
            playerService.OnQuestProgressSync -= OnQuestProgressSync;

            // Buttons
            closeButton.onClick.RemoveAllListeners();
            questTabButton.onClick.RemoveAllListeners();
            progressTabButton.onClick.RemoveAllListeners();
            identificationTabButton.onClick.RemoveAllListeners();
            deliveryTabButton.onClick.RemoveAllListeners();
            expeditionTabButton.onClick.RemoveAllListeners();
            gachaCloseButton.onClick.RemoveAllListeners();
            searchField.onEndEdit.RemoveAllListeners();

            ClearQuestItems();
            ClearProgressItems();
        }

        public void Open()
        {
            canvas.SetActive(true);
            ShowMainTab(isProgressTab);
        }

        public void Close()
        {
            CloseGachaPopup();
            canvas.SetActive(false);
            ClearQuestItems();
            ClearProgressItems();
        }

        private void SetInteractable(
            bool interactable)
        {
            isInteractable = interactable;
            closeButton.interactable = interactable;
            searchField.interactable = interactable;
            UpdateTabButtons();

            foreach (QuestItem item in questItems)
                item.SetInteractable(interactable);
        }

        #region Tabs
        private void ShowMainTab(
            bool progress)
        {
            isProgressTab = progress;
            questPanel.SetActive(!progress);
            progressPanel.SetActive(progress);
            UpdateTabButtons();

            if (progress)
                ClearQuestItems();
            else
                ClearProgressItems();

            Fetch();
        }

        private void ShowTab(
            QuestType type)
        {
            currentType = type;
            UpdateTabButtons();
            Fetch();
        }

        private void UpdateTabButtons()
        {
            // The active tab is disabled so it reads as selected
            questTabButton.interactable = isInteractable && isProgressTab;
            progressTabButton.interactable = isInteractable && !isProgressTab;
            identificationTabButton.interactable = isInteractable && currentType != QuestType.Identification;
            deliveryTabButton.interactable = isInteractable && currentType != QuestType.Delivery;
            expeditionTabButton.interactable = isInteractable && currentType != QuestType.Expedition;
        }
        #endregion

        #region Quest Items
        // Type tabs and search are shared: they filter whichever main tab is shown
        private void Fetch()
        {
            if (isProgressTab)
            {
                RenderProgress();
                return;
            }

            if (!canvas.activeSelf)
                return;

            QuestType type = currentType;
            string searchTerm = searchField.text;

            AsyncHelper.Run(uiService, async () =>
            {
                var result = await questService.FetchQuests(type, searchTerm);

                // Drop stale responses when the user switched tab/search mid-request
                if (type != currentType || searchTerm != searchField.text || !canvas.activeSelf || isProgressTab)
                    return;

                Render(result?.Items);
            });
        }

        private void Render(
            List<QuestInstanceDTO> quests)
        {
            ClearQuestItems();

            if (quests == null)
                return;

            foreach (QuestInstanceDTO quest in quests)
            {
                string questId = quest.Id;
                QuestItem questItem = Instantiate(questItemPrefab, content);
                questItem.Render(quest, () => Accept(questId));
                questItem.SetInteractable(isInteractable);
                questItems.Add(questItem);
            }
        }

        private void Accept(
            string questInstanceId)
        {
            AsyncHelper.Run(uiService, async () =>
            {
                await questService.AcceptQuest(questInstanceId);
                Close();
            });
        }

        private void ClearQuestItems()
        {
            foreach (QuestItem item in questItems)
            {
                if (item != null)
                    Destroy(item.gameObject);
            }

            questItems.Clear();
        }
        #endregion

        #region Progress Items
        private void OnQuestProgressSync(
            bool fromServer)
        {
            RenderProgress();
        }

        private void RenderProgress()
        {
            if (!canvas.activeSelf || !isProgressTab)
                return;

            // Only active quests and ones waiting for reward claim
            var entries = playerService?.Runtime?.Components?
                .OfType<QuestProgressInstanceDTO>().FirstOrDefault()?.Entries?
                .Where(x => x.Status == QuestProgressStatus.InProgress || x.Status == QuestProgressStatus.Completed)
                .ToList();

            int version = ++progressRenderVersion;
            QuestType type = currentType;
            string searchTerm = searchField.text?.Trim() ?? string.Empty;
            string locale = localizeService.CurrentLocale;

            AsyncHelper.Run(async () =>
            {
                var rows = new List<(QuestProgressEntryDTO Entry, QuestInstanceDTO Quest)>();
                foreach (var entry in entries ?? new List<QuestProgressEntryDTO>())
                {
                    var quest = await questService.FetchQuest(entry.QuestInstanceId);
                    if (quest == null || quest.Type != type)
                        continue;

                    // Progress lives on the client, so search matches the shown description locally
                    if (searchTerm.Length > 0 &&
                        QuestItem.GetDescription(quest, locale).IndexOf(searchTerm, System.StringComparison.OrdinalIgnoreCase) < 0)
                        continue;

                    rows.Add((entry, quest));
                }

                // Drop stale renders when a newer sync arrived or the tab closed mid-fetch
                if (version != progressRenderVersion || this == null || !canvas.activeSelf || !isProgressTab)
                    return;

                ClearProgressItems();
                foreach (var (entry, quest) in rows)
                {
                    var item = Instantiate(questProgressItemPrefab, progressContent);
                    item.Render(entry, quest, () => Claim(item, entry, quest));
                    progressItems.Add(item);
                }
            });
        }

        private void Claim(
            QuestProgressItem item,
            QuestProgressEntryDTO entry,
            QuestInstanceDTO quest)
        {
            // Block double claims; the Rewarded sync removes the row on success
            item.SetClaimInteractable(false);
            OpenGachaPopup();

            AsyncHelper.Run(uiService, async () =>
            {
                try
                {
                    // A delivery is handed in and rewarded with the same click
                    if (entry.Status == QuestProgressStatus.InProgress)
                        await questService.DeliverQuest(quest.Id);

                    var reward = await questService.ClaimReward(quest.Id);

                    // The view may have closed while the claim was in flight
                    if (gachaPopupRoot.gameObject.activeInHierarchy)
                        gachaCoroutine = StartCoroutine(Roll(quest.QuestRewardConfig, reward));
                }
                catch
                {
                    CloseGachaPopup();
                    if (item != null)
                        item.SetClaimInteractable(true);
                    throw;
                }
            });
        }

        private void ClearProgressItems()
        {
            foreach (var item in progressItems)
            {
                if (item != null)
                    Destroy(item.gameObject);
            }

            progressItems.Clear();
        }
        #endregion

        #region Gacha Popup
        private void OpenGachaPopup()
        {
            gachaPopupRoot.gameObject.SetActive(true);

            // Park the machine above the top edge, still, until the reward arrives
            gachaMachineAnimator.enabled = false;
            machineRect.anchoredPosition = MachineStart();
            gachaItemIcon.enabled = false;
            gachaResultText.text = string.Empty;
            gachaCloseButton.gameObject.SetActive(false);
        }

        private void CloseGachaPopup()
        {
            if (gachaCoroutine != null)
                StopCoroutine(gachaCoroutine);
            gachaCoroutine = null;

            gachaPopupRoot.gameObject.SetActive(false);
        }

        private Vector2 MachineStart()
        {
            return machineCenter + new Vector2(0f, gachaPopupRoot.rect.height / 2f + machineRect.rect.height / 2f);
        }

        // Result is already decided by the server; the roll is only a visual
        private IEnumerator Roll(
            QuestRewardConfig config,
            ItemInstanceDTO result)
        {
            // Fall straight down to center
            Vector2 start = MachineStart();
            float elapsed = 0f;
            while (elapsed < machineFallDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / machineFallDuration);
                machineRect.anchoredPosition = Vector2.LerpUnclamped(start, machineCenter, t * t);
                yield return null;
            }
            machineRect.anchoredPosition = machineCenter;

            // Landed: restart the default clip from frame 0, then wait it out
            gachaMachineAnimator.enabled = true;
            gachaMachineAnimator.Rebind();
            yield return null;
            AnimatorStateInfo state = gachaMachineAnimator.GetCurrentAnimatorStateInfo(0);
            yield return new WaitForSecondsRealtime(state.length / Mathf.Max(state.speed, 0.01f));

            var icons = new List<Sprite>();
            foreach (GachaRewardEntryDTO entry in config?.Entries ?? new List<GachaRewardEntryDTO>())
            {
                if (itemCatalog.TryGet(entry.ItemDefinitionId, out ItemAsset asset) && asset.icon != null)
                    icons.Add(asset.icon);
            }

            gachaItemIcon.enabled = true;
            elapsed = 0f;
            int index = 0;
            while (elapsed < rollDuration && icons.Count > 0)
            {
                gachaItemIcon.sprite = icons[index++ % icons.Count];
                yield return new WaitForSecondsRealtime(rollIconInterval);
                elapsed += rollIconInterval;
            }

            gachaItemIcon.sprite = itemCatalog.TryGet(result.DefinitionID, out ItemAsset resultAsset)
                ? resultAsset.icon
                : null;
            gachaResultText.text = $"x{result.Amount}";
            gachaCloseButton.gameObject.SetActive(true);
            gachaCoroutine = null;
        }
        #endregion
        #endregion
    }
}
