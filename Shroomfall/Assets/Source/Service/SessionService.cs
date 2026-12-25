using Assets.Source.Core;
using Assets.Source.Enum;
using Assets.Source.UI.Model;
using Assets.Source.Utility;
using Contract.DTO.Feature.Game.Command;
using Contract.DTO.Feature.Connection.Command;
using Contract.DTO.Feature.Connection.Response;
using System.Threading.Tasks;

namespace Assets.Source.Service
{
    public class SessionService : IService
    {
        #region Attributes
        private GameService gameService;
        private AuthService authService;
        private PartyService partyService;
        #endregion

        #region Properties
        public bool IsInitialized { get; private set; }
        #endregion

        public SessionService() { }

        #region Methods
        public Task InitializeAsync()
        {
            gameService = ServiceProvider.Get<GameService>();
            authService = ServiceProvider.Get<AuthService>();
            partyService = ServiceProvider.Get<PartyService>();

            IsInitialized = true;
            return Task.CompletedTask;
        }

        public async Task ShutdownAsync()
        {
            // Not logged in: there is no server session to unload
            if (authService?.Token == null)
                return;

            await UnloadSession();
        }

        #region Senders
        public async Task<ExistedSessionDTO> FetchSessions()
        {
            return await HttpCaller.GetAsync<ExistedSessionDTO>(
                $"{Configuration.CONNECTION_CONTROLLER}sessions");
        }

        public async Task BackHomeAsync()
        {
            var data = await HttpCaller.PostAsync<object, SaveGameDTO>(
                $"{Configuration.GAME_CONTROLLER}back-home", new { });

            gameService.ConstructWorld(data);
        }

        public async Task EnterHubAsync(
            string hubRoomSpatialId)
        {
            var data = await HttpCaller.PostAsync<object, SaveGameDTO>(
                $"{Configuration.GAME_CONTROLLER}enter-hub/{hubRoomSpatialId}", new { });

            gameService.ConstructWorld(data);
        }

        public async Task BoardTutorialBoatAsync()
        {
            var data = await HttpCaller.PostAsync<object, SaveGameDTO>(
                $"{Configuration.GAME_CONTROLLER}tutorial/board-boat", new { });

            gameService.ConstructWorld(data);
        }

        public async Task FinishTutorialLandAsync()
        {
            var data = await HttpCaller.PostAsync<object, SaveGameDTO>(
                $"{Configuration.GAME_CONTROLLER}tutorial/finish-land", new { });

            gameService.ConstructWorld(data);
        }

        public async Task LoadSession(
            string playerInstanceId)
        {
            var dto = new LoadSessionDTO
            {
                PlayerInstanceID = playerInstanceId
            };

            var data = await HttpCaller.PostAsync<LoadSessionDTO, SaveGameDTO>(
                $"{Configuration.CONNECTION_CONTROLLER}session/load", dto);

            gameService.ConstructWorld(data);

            // Rejoining a run (or a pending party) after a reconnect: pick the party state back up
            AsyncHelper.Run(() => partyService.RefreshMyParty());
        }

        public async Task ResyncSession()
        {
            var data = await HttpCaller.PostAsync<object, SaveGameDTO>(
                $"{Configuration.CONNECTION_CONTROLLER}session/resync", new { });

            gameService.ConstructWorld(data);
            AsyncHelper.Run(() => partyService.RefreshMyParty());
        }

        public async Task CreateSession(
            string roomDefinitionId,
            string playerName,
            CharacterAppearanceModel appearance)
        {
            string Layer(AppearanceLayer layer) => appearance.LayerIDs[(int)layer] ?? string.Empty;

            var dto = new CreateSessionDTO
            {
                RoomDefinitionID = roomDefinitionId,
                PlayerName = playerName?.Trim() ?? string.Empty,
                Appearance = new UpdatePlayerAppearanceDTO
                {
                    SkinColor = ColorHelper.ToHSV(appearance.SkinColor),
                    HairID = Layer(AppearanceLayer.Hair),
                    ShirtID = Layer(AppearanceLayer.Shirt),
                    PantID = Layer(AppearanceLayer.Pant),
                    ShoeID = Layer(AppearanceLayer.Shoe),
                    AccessoryID = Layer(AppearanceLayer.Accessory),
                }
            };

            await HttpCaller.PostAsync<object, CreateSessionDTO>(
                $"{Configuration.CONNECTION_CONTROLLER}session", dto);
        }

        public async Task UnloadSession()
        {
            await HttpCaller.PostAsync<object, VoidResponse>(
                $"{Configuration.CONNECTION_CONTROLLER}session/unload",
                new { });
        }
        #endregion

        #region Receivers
        public void OnPlayerRespawned(
            SaveGameDTO dto)
        {
            CoroutineRunner.Instance.Schedule(() =>
            {
                if (dto == null)
                    return;

                gameService.ConstructWorld(dto);
            });
        }
        #endregion
        #endregion
    }
}