using Assets.Source.Core;
using Assets.Source.Enum;
using Assets.Source.Utility;
using Contract.DTO.Feature.Connection.Response;
using Contract.DTO.Feature.Party.Command;
using Contract.DTO.Feature.Party.Response;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Assets.Source.Service
{
    public class PartyService : IService
    {
        #region Attributes
        private GameService gameService;
        private UIService uiService;
        private LocalizeService localizeService;
        #endregion

        #region Properties
        public bool IsInitialized { get; private set; }

        public PartyDTO Current { get; private set; }

        public event Action OnPartyChanged;
        public event Action<List<PartyDTO>> OnPendingPartiesChanged;
        #endregion

        public PartyService() { }

        #region Methods
        public Task InitializeAsync()
        {
            gameService = ServiceProvider.Get<GameService>();
            uiService = ServiceProvider.Get<UIService>();
            localizeService = ServiceProvider.Get<LocalizeService>();

            IsInitialized = true;
            return Task.CompletedTask;
        }

        public Task ShutdownAsync()
        {
            return Task.CompletedTask;
        }

        private void SetCurrent(
            PartyDTO party)
        {
            Current = party;
            OnPartyChanged?.Invoke();
        }

        #region Senders
        public async Task<List<PartyDTO>> FetchPendingParties()
        {
            return await HttpCaller.GetAsync<List<PartyDTO>>(Configuration.PARTY_CONTROLLER)
                ?? new List<PartyDTO>();
        }

        public async Task RefreshMyParty()
        {
            var party = await HttpCaller.GetAsync<PartyDTO>($"{Configuration.PARTY_CONTROLLER}me");
            CoroutineRunner.Instance.Schedule(() => SetCurrent(party));
        }

        public async Task CreateParty(
            string runDefinitionId,
            int startLevel)
        {
            var dto = new CreatePartyDTO
            {
                RunDefinitionID = runDefinitionId,
                StartLevel = startLevel
            };

            var party = await HttpCaller.PostAsync<CreatePartyDTO, PartyDTO>(Configuration.PARTY_CONTROLLER, dto);
            CoroutineRunner.Instance.Schedule(() => SetCurrent(party));
        }

        public async Task JoinParty(
            string code)
        {
            var party = await HttpCaller.PostAsync<object, PartyDTO>(
                $"{Configuration.PARTY_CONTROLLER}join/{Uri.EscapeDataString(code.Trim())}", new { });
            CoroutineRunner.Instance.Schedule(() => SetCurrent(party));
        }

        public async Task LeaveParty()
        {
            await HttpCaller.PostAsync<object, VoidResponse>($"{Configuration.PARTY_CONTROLLER}leave", new { });
            CoroutineRunner.Instance.Schedule(() => SetCurrent(null));
        }

        public async Task KickMember(
            string targetUserId)
        {
            await HttpCaller.PostAsync<object, VoidResponse>(
                $"{Configuration.PARTY_CONTROLLER}kick/{Uri.EscapeDataString(targetUserId)}", new { });
        }

        public async Task StartRun()
        {
            await HttpCaller.PostAsync<object, VoidResponse>($"{Configuration.PARTY_CONTROLLER}start", new { });
        }
        #endregion

        #region Receivers
        public void OnPendingPartiesUpdated(
            List<PartyDTO> parties)
        {
            CoroutineRunner.Instance.Schedule(() => OnPendingPartiesChanged?.Invoke(parties ?? new List<PartyDTO>()));
        }

        public void OnPartyUpdated(
            PartyDTO dto)
        {
            CoroutineRunner.Instance.Schedule(() => SetCurrent(dto));
        }

        public void OnPartyRemoved(
            PartyRemovedDTO dto)
        {
            CoroutineRunner.Instance.Schedule(() =>
            {
                SetCurrent(null);
                if (dto != null)
                    uiService.ShowToast(ToastType.Information, localizeService.Get($"party.removed.{dto.Reason}"));
            });
        }

        public void OnPartyRoomChanged(
            SaveGameDTO dto)
        {
            CoroutineRunner.Instance.Schedule(() =>
            {
                if (dto == null)
                    return;

                uiService.TransitionRoom(() =>
                {
                    gameService.ConstructWorld(dto);
                    return Task.CompletedTask;
                });
            });
        }
        #endregion
        #endregion
    }
}
