using Assets.Source.Core;
using Assets.Source.Data;
using Assets.Source.Service;
using Assets.Source.UI.Component.Party;
using Assets.Source.UI.Component.Shared;
using Assets.Source.UI.Model;
using Assets.Source.Utility;
using Contract;
using Contract.DTO.Definition.LocalizationDomain;
using Contract.DTO.Feature.Party.Response;
using Contract.DTO.Runtime.EntityDomain.Component;
using Contract.Enum.WorldDomain;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Source.UI.Feature.Common
{
    public class TravelBoardView : MonoBehaviour
    {
        #region Attributes
        [Header("Root")]
        [SerializeField] private GameObject canvas;

        [Header("Buttons")]
        [SerializeField] private Button closeButton;

        [Header("Party - not in one")]
        [SerializeField] private GameObject noPartyPanel;
        [SerializeField] private Button joinTabButton;
        [SerializeField] private Button createTabButton;

        [Header("Party - join tab")]
        [SerializeField] private GameObject joinPartyPanel;
        [SerializeField] private TMP_InputField codeInput;
        [SerializeField] private Button joinCodeButton;
        [SerializeField] private Transform pendingContent;
        [SerializeField] private PartyEntry pendingEntryPrefab;

        [Header("Party - create tab")]
        [SerializeField] private GameObject createPartyPanel;
        [SerializeField] private GameObject runSelectionPage;
        [SerializeField] private Transform runContent;
        [SerializeField] private RunItem runItemPrefab;
        [SerializeField] private RunCatalogSO runCatalog;
        [SerializeField] private GameObject levelSelectionPage;
        [SerializeField] private List<RunMapModel> runMaps = new();
        [SerializeField] private Color lockedLevelTint = new(0.45f, 0.45f, 0.45f, 1f);
        [SerializeField] private Button levelBackButton;
        [SerializeField] private TMP_Text runNameText;
        [SerializeField] private TMP_Text runDescriptionText;
        [SerializeField] private TMP_Text levelNameText;
        [SerializeField] private TMP_Text levelDescriptionText;

        [Header("Party - my party")]
        [SerializeField] private GameObject myPartyPanel;
        [SerializeField] private TMP_Text partyCodeText;
        [SerializeField] private TMP_Text myRunNameText;
        [SerializeField] private TMP_Text myRunDescriptionText;
        [SerializeField] private TMP_Text myLevelNameText;
        [SerializeField] private TMP_Text myLevelDescriptionText;
        [SerializeField] private Transform memberContent;
        [SerializeField] private PartyMemberEntry memberEntryPrefab;
        [SerializeField] private EntityCatalogSO entityCatalog;
        [SerializeField] private Button leavePartyButton;
        [SerializeField] private Button startRunButton;

        private UIService uiService;
        private PartyService partyService;
        private PlayerService playerService;
        private LocalizeService localizeService;
        private DefinitionService definitionService;
        private readonly List<RunItem> runItems = new();
        private RunMapModel selectedRun;
        private string selectedRunId;
        private int selectedLevel;
        private bool isCreateTab;
        private bool isInteractable = true;
        #endregion

        #region Properties
        #endregion

        #region Methods
        public void Awake()
        {
            uiService = ServiceProvider.Get<UIService>();
            partyService = ServiceProvider.Get<PartyService>();
            playerService = ServiceProvider.Get<PlayerService>();
            localizeService = ServiceProvider.Get<LocalizeService>();
            definitionService = ServiceProvider.Get<DefinitionService>();

            // UI Service
            uiService.OnTravelBoardRequested += Open;
            uiService.OnCloseAllPopupsRequested += Close;
            uiService.OnGlobalInteractableChanged += SetInteractable;

            // Buttons
            closeButton.onClick.AddListener(Close);
            foreach (var map in runMaps)
                foreach (var level in map.Levels)
                {
                    int number = level.LevelNumber;
                    level.Button.onClick.AddListener(() =>
                    {
                        // Locked levels still show their name and description
                        SelectLevel(number);
                        if (IsLevelOpen(number))
                            CreateParty();
                    });
                    // Hovering shows the level's name and description too
                    level.Button.gameObject.AddComponent<PointerEnterRelay>().OnEntered += () => SelectLevel(number);
                }
            levelBackButton.onClick.AddListener(ShowRunSelection);

            joinTabButton.onClick.AddListener(() => ShowTab(false));
            createTabButton.onClick.AddListener(() => ShowTab(true));
            joinCodeButton.onClick.AddListener(() => JoinParty(codeInput.text));
            leavePartyButton.onClick.AddListener(LeaveParty);
            startRunButton.onClick.AddListener(StartRun);

            // Party
            partyService.OnPartyChanged += RenderParty;
            partyService.OnPendingPartiesChanged += OnPendingPartiesChanged;
            codeInput.characterLimit = Constraint.PARTY_CODE_LENGTH;
            codeInput.contentType = TMP_InputField.ContentType.IntegerNumber;

            canvas.SetActive(false);
        }

        private void OnDestroy()
        {
            // UI Service
            uiService.OnTravelBoardRequested -= Open;
            uiService.OnCloseAllPopupsRequested -= Close;
            uiService.OnGlobalInteractableChanged -= SetInteractable;

            // Buttons
            closeButton.onClick.RemoveAllListeners();
            foreach (var map in runMaps)
                foreach (var level in map.Levels)
                    level.Button.onClick.RemoveAllListeners();
            levelBackButton.onClick.RemoveAllListeners();

            joinTabButton.onClick.RemoveAllListeners();
            createTabButton.onClick.RemoveAllListeners();
            joinCodeButton.onClick.RemoveAllListeners();
            leavePartyButton.onClick.RemoveAllListeners();
            startRunButton.onClick.RemoveAllListeners();

            // Party
            partyService.OnPartyChanged -= RenderParty;
            partyService.OnPendingPartiesChanged -= OnPendingPartiesChanged;
        }

        public void Open()
        {
            canvas.SetActive(true);

            ShowTab(false);
            RenderRuns();
            ShowRunSelection();
            Refresh();
        }

        private void SetInteractable(
            bool interactable)
        {
            isInteractable = interactable;
            closeButton.interactable = interactable;
            joinCodeButton.interactable = interactable;
            UpdateTabButtons();
            UpdatePickButtons();
            levelBackButton.interactable = interactable;
            leavePartyButton.interactable = interactable;
            startRunButton.interactable = interactable;
        }

        public void Close()
        {
            canvas.SetActive(false);
        }

        #region Tabs
        private void ShowTab(
            bool create)
        {
            isCreateTab = create;
            joinPartyPanel.SetActive(!create);
            createPartyPanel.SetActive(create);
            UpdateTabButtons();
        }

        private void UpdateTabButtons()
        {
            // The active tab is disabled so it reads as selected
            joinTabButton.interactable = isInteractable && isCreateTab;
            createTabButton.interactable = isInteractable && !isCreateTab;
        }
        #endregion

        #region Party
        private void Refresh()
        {
            AsyncHelper.Run(uiService, async () =>
            {
                await partyService.RefreshMyParty();
                var pending = await partyService.FetchPendingParties();
                CoroutineRunner.Instance.Schedule(() => RenderPending(pending));
            });
        }

        private void RenderRuns()
        {
            for (int i = runContent.childCount - 1; i >= 0; i--)
                Destroy(runContent.GetChild(i).gameObject);
            runItems.Clear();

            foreach (var run in definitionService.Snapshot.Runs.Where(r => runMaps.Any(m => m.RunId == r.Id)))
            {
                runCatalog.TryGet(run.Id, out var asset);
                var item = Instantiate(runItemPrefab, runContent);
                item.Bind(run.Id,
                    asset?.icon,
                    definitionService.GetLocalizedText($"run.{run.Id}.name"),
                    definitionService.GetLocalizedText($"run.{run.Id}.description"),
                    SelectRun);
                runItems.Add(item);
            }
            UpdatePickButtons();
        }

        private void ShowRunSelection()
        {
            selectedRun = null;
            selectedRunId = null;
            runNameText.gameObject.SetActive(false);
            runDescriptionText.gameObject.SetActive(false);
            SelectLevel(0);
            runSelectionPage.SetActive(true);
            levelSelectionPage.SetActive(false);
        }

        private void SelectRun(
            string runId)
        {
            var map = runMaps.FirstOrDefault(m => m.RunId == runId);
            if (map == null)
                return;

            selectedRun = map;
            selectedRunId = runId;
            runNameText.text = definitionService.GetLocalizedText($"run.{runId}.name");
            runDescriptionText.text = definitionService.GetLocalizedText($"run.{runId}.description");
            runNameText.gameObject.SetActive(true);
            runDescriptionText.gameObject.SetActive(true);
            foreach (var m in runMaps)
                m.Map.SetActive(m == map);

            runSelectionPage.SetActive(false);
            levelSelectionPage.SetActive(true);
            SelectLevel(0);
            UpdatePickButtons();
        }

        private void UpdatePickButtons()
        {
            bool canPick = isInteractable && partyService.Current == null;
            foreach (var item in runItems)
                item.SetInteractable(canPick);

            if (selectedRun == null)
                return;

            // Every level stays clickable to read it; the ones that can't be started are greyed out
            foreach (var level in selectedRun.Levels)
            {
                level.Button.interactable = isInteractable;
                if (level.Button.targetGraphic != null)
                    level.Button.targetGraphic.color = IsLevelOpen(level.LevelNumber) ? Color.white : lockedLevelTint;
            }
        }

        // Startable: outside a party, at or below the player's level, and defined for the run
        private bool IsLevelOpen(
            int level)
        {
            return isInteractable
                && partyService.Current == null
                && level <= PlayerLevel()
                && definitionService.Snapshot.RunLevels.Any(l => l.RunDefinitionID == selectedRunId && l.LevelNumber == level);
        }

        private void SelectLevel(
            int level)
        {
            selectedLevel = level;
            var text = LevelText(selectedRunId, level);

            levelNameText.text = definitionService.GetLocalizedText(text?.NameKey);
            levelDescriptionText.text = definitionService.GetLocalizedText(text?.DescriptionKey);
            levelNameText.gameObject.SetActive(level > 0);
            levelDescriptionText.gameObject.SetActive(level > 0);
        }

        private LocalizedTextDTO LevelText(
            string runId,
            int level)
        {
            var room = definitionService.Snapshot.RunLevels
                .FirstOrDefault(l => l.RunDefinitionID == runId && l.LevelNumber == level)?.RoomDefinitionID;
            return definitionService.Snapshot.Rooms.FirstOrDefault(r => r.Id == room)?.Presentation?.LocalizedText;
        }

        private Sprite ClassIcon(
            string entityDefinitionId)
        {
            return entityCatalog.TryGet(entityDefinitionId ?? string.Empty, out var asset) ? asset.icon : null;
        }

        private void CreateParty()
        {
            if (string.IsNullOrWhiteSpace(selectedRunId) || selectedLevel <= 0 || partyService.Current != null)
                return;

            AsyncHelper.Run(uiService, () => partyService.CreateParty(selectedRunId, selectedLevel));
        }

        private void JoinParty(
            string code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return;

            AsyncHelper.Run(uiService, () => partyService.JoinParty(code));
        }

        private void LeaveParty()
        {
            AsyncHelper.Run(uiService, () => partyService.LeaveParty());
        }

        private void StartRun()
        {
            Close();
            AsyncHelper.Run(uiService, () => partyService.StartRun());
        }

        private void KickMember(
            string userId)
        {
            AsyncHelper.Run(uiService, () => partyService.KickMember(userId));
        }

        private void RenderParty()
        {
            if (!canvas.activeSelf)
                return;

            var party = partyService.Current;
            noPartyPanel.SetActive(party == null);
            myPartyPanel.SetActive(party != null);
            UpdatePickButtons();

            for (int i = memberContent.childCount - 1; i >= 0; i--)
                Destroy(memberContent.GetChild(i).gameObject);

            if (party == null)
                return;

            var myUserId = party.Members.FirstOrDefault(m => m.PlayerInstanceID == playerService.Runtime?.Id)?.UserID;
            bool isOwner = myUserId != null && myUserId == party.OwnerUserID;
            bool pending = party.State == PartyState.Pending;

            partyCodeText.text = string.Format(localizeService.Get("travel-board-view.my-party-code"), party.Code);

            // The run and the level the party starts at
            var levelText = LevelText(party.RunDefinitionID, party.StartLevel);
            myRunNameText.text = definitionService.GetLocalizedText($"run.{party.RunDefinitionID}.name");
            myRunDescriptionText.text = definitionService.GetLocalizedText($"run.{party.RunDefinitionID}.description");
            myLevelNameText.text = definitionService.GetLocalizedText(levelText?.NameKey);
            myLevelDescriptionText.text = definitionService.GetLocalizedText(levelText?.DescriptionKey);
            startRunButton.gameObject.SetActive(isOwner && pending);

            foreach (var member in party.Members)
            {
                var entry = Instantiate(memberEntryPrefab, memberContent);
                var className = definitionService.GetLocalizedText(definitionService.GetEntityDefinition(member.EntityDefinitionID)?.Presentation?.LocalizedText?.NameKey);
                var text = string.Format(localizeService.Get("travel-board-view.member-line"),
                    member.Level,
                    member.UserID == party.OwnerUserID ? localizeService.Get("travel-board-view.member-owner") : "",
                    member.IsOnline ? "" : localizeService.Get("travel-board-view.member-offline"),
                    member.PlayerName,
                    className);
                entry.Bind(member, ClassIcon(member.EntityDefinitionID), text, isOwner && pending && member.UserID != myUserId, KickMember);
            }
        }

        private void OnPendingPartiesChanged(
            List<PartyDTO> parties)
        {
            if (canvas.activeSelf)
                RenderPending(parties);
        }

        private void RenderPending(
            List<PartyDTO> parties)
        {
            RenderParty();

            for (int i = pendingContent.childCount - 1; i >= 0; i--)
                Destroy(pendingContent.GetChild(i).gameObject);

            int level = PlayerLevel();
            foreach (var party in parties)
            {
                var entry = Instantiate(pendingEntryPrefab, pendingContent);
                bool canJoin = partyService.Current == null
                    && level >= party.StartLevel
                    && party.Members.Count < Constraint.PARTY_MAX_MEMBERS;
                var levelLabel = string.Format(localizeService.Get("travel-board-view.party-level"),
                    party.StartLevel,
                    definitionService.GetLocalizedText(LevelText(party.RunDefinitionID, party.StartLevel)?.NameKey));
                entry.Bind(party,
                    definitionService.GetLocalizedText($"run.{party.RunDefinitionID}.name"),
                    levelLabel,
                    ClassIcon,
                    canJoin,
                    JoinParty);
            }
        }

        private int PlayerLevel()
        {
            return playerService.Runtime?.Components?.OfType<CharacteristicInstanceDTO>().FirstOrDefault()?.CurrentLevel ?? 1;
        }
        #endregion
        #endregion
    }
}
