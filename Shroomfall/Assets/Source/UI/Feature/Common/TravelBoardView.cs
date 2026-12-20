using Assets.Source.Core;
using Assets.Source.Data;
using Assets.Source.Service;
using Assets.Source.UI.Component.Party;
using Assets.Source.UI.Model;
using Assets.Source.Utility;
using Contract;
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
        [SerializeField] private List<RunButtonModel> runButtons = new();
        [SerializeField] private Transform levelContent;
        [SerializeField] private LevelItem levelItemPrefab;
        [SerializeField] private RoomCatalogSO roomCatalog;

        [Header("Party - my party")]
        [SerializeField] private GameObject myPartyPanel;
        [SerializeField] private TMP_Text partyCodeText;
        [SerializeField] private TMP_Text partySummaryText;
        [SerializeField] private Transform memberContent;
        [SerializeField] private PartyMemberEntry memberEntryPrefab;
        [SerializeField] private Button leavePartyButton;
        [SerializeField] private Button startRunButton;

        private UIService uiService;
        private PartyService partyService;
        private PlayerService playerService;
        private LocalizeService localizeService;
        private DefinitionService definitionService;
        private readonly List<LevelItem> levelItems = new();
        private string selectedRunId;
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
            foreach (var runButton in runButtons)
            {
                string runId = runButton.RunId;
                runButton.Button.onClick.AddListener(() => RenderLevels(runId));
            }

            joinTabButton.onClick.AddListener(() => ShowTab(false));
            createTabButton.onClick.AddListener(() => ShowTab(true));
            joinCodeButton.onClick.AddListener(() => JoinParty(codeInput.text));
            leavePartyButton.onClick.AddListener(LeaveParty);
            startRunButton.onClick.AddListener(StartRun);

            // Party
            partyService.OnPartyChanged += RenderParty;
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
            foreach (var runButton in runButtons)
                runButton.Button.onClick.RemoveAllListeners();

            joinTabButton.onClick.RemoveAllListeners();
            createTabButton.onClick.RemoveAllListeners();
            joinCodeButton.onClick.RemoveAllListeners();
            leavePartyButton.onClick.RemoveAllListeners();
            startRunButton.onClick.RemoveAllListeners();

            // Party
            partyService.OnPartyChanged -= RenderParty;
        }

        public void Open()
        {
            canvas.SetActive(true);

            ShowTab(false);
            RenderLevels(selectedRunId ?? runButtons.FirstOrDefault()?.RunId);
            Refresh();
        }

        private void SetInteractable(
            bool interactable)
        {
            isInteractable = interactable;
            closeButton.interactable = interactable;
            // A run can only be picked while not already in a party
            foreach (var runButton in runButtons)
                runButton.Button.interactable = interactable && partyService.Current == null;

            joinCodeButton.interactable = interactable;
            UpdateTabButtons();
            foreach (var item in levelItems)
                item.SetInteractable(interactable && partyService.Current == null);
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

        // Picking a run lists its levels; levels above the player's level stay locked
        private void RenderLevels(
            string runId)
        {
            if (string.IsNullOrWhiteSpace(runId))
                return;

            selectedRunId = runId;
            for (int i = levelContent.childCount - 1; i >= 0; i--)
                Destroy(levelContent.GetChild(i).gameObject);
            levelItems.Clear();

            int playerLevel = PlayerLevel();
            bool canCreate = partyService.Current == null;
            foreach (var runLevel in definitionService.Snapshot.RunLevels
                .Where(l => l.RunDefinitionID == runId)
                .OrderBy(l => l.LevelNumber))
            {
                roomCatalog.TryGet(runLevel.RoomDefinitionID, out var room);
                var item = Instantiate(levelItemPrefab, levelContent);
                item.Bind(runLevel.LevelNumber, room?.icon, runLevel.LevelNumber <= playerLevel, CreateParty);
                item.SetInteractable(canCreate);
                levelItems.Add(item);
            }
        }

        // Picking a level creates a pending party for the selected run; OnPartyChanged then shows the my-party panel
        private void CreateParty(
            int startLevel)
        {
            if (string.IsNullOrWhiteSpace(selectedRunId) || partyService.Current != null)
                return;

            AsyncHelper.Run(uiService, () => partyService.CreateParty(selectedRunId, startLevel));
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
            foreach (var runButton in runButtons)
                runButton.Button.interactable = party == null;
            foreach (var item in levelItems)
                item.SetInteractable(party == null);

            for (int i = memberContent.childCount - 1; i >= 0; i--)
                Destroy(memberContent.GetChild(i).gameObject);

            if (party == null)
                return;

            var myUserId = party.Members.FirstOrDefault(m => m.PlayerInstanceID == playerService.Runtime?.Id)?.UserID;
            bool isOwner = myUserId != null && myUserId == party.OwnerUserID;
            bool pending = party.State == PartyState.Pending;

            partyCodeText.text = party.Code;
            partySummaryText.text = Summary(party);
            startRunButton.gameObject.SetActive(isOwner && pending);

            foreach (var member in party.Members)
            {
                var entry = Instantiate(memberEntryPrefab, memberContent);
                var text = string.Format(localizeService.Get("travel-board-view.member-line"),
                    member.Level,
                    member.UserID == party.OwnerUserID ? localizeService.Get("travel-board-view.member-owner") : "",
                    member.IsOnline ? "" : localizeService.Get("travel-board-view.member-offline"));
                entry.Bind(member, text, isOwner && pending && member.UserID != myUserId, KickMember);
            }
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
                entry.Bind(party, Summary(party), canJoin, JoinParty);
            }
        }

        private string Summary(
            PartyDTO party)
        {
            return string.Format(localizeService.Get("travel-board-view.party-summary"),
                party.RunDefinitionID,
                party.State == PartyState.Running ? party.CurrentLevel : party.StartLevel,
                party.FinalLevel,
                party.Members.Count,
                Constraint.PARTY_MAX_MEMBERS);
        }

        private int PlayerLevel()
        {
            return playerService.Runtime?.Components?.OfType<CharacteristicInstanceDTO>().FirstOrDefault()?.CurrentLevel ?? 1;
        }
        #endregion
        #endregion
    }
}
