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
    public class CharacterService : IService
    {
        #region Attributes
        private GameService gameService;
        private AuthService authService;
        private PartyService partyService;
        #endregion

        #region Properties
        public bool IsInitialized { get; private set; }
        #endregion

        public CharacterService() { }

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
            // Not logged in: there is no loaded character to unload
            if (authService?.Token == null)
                return;

            await UnloadCharacter();
        }

        #region Senders
        public async Task<ExistedCharacterDTO> FetchCharacters()
        {
            return await HttpCaller.GetAsync<ExistedCharacterDTO>(
                $"{Configuration.CONNECTION_CONTROLLER}characters");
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

        public async Task LoadCharacter(
            string playerInstanceId)
        {
            var dto = new LoadCharacterDTO
            {
                PlayerInstanceID = playerInstanceId
            };

            var data = await HttpCaller.PostAsync<LoadCharacterDTO, SaveGameDTO>(
                $"{Configuration.CONNECTION_CONTROLLER}character/load", dto);

            gameService.ConstructWorld(data);

            // Rejoining a run (or a pending party) after a reconnect: pick the party state back up
            AsyncHelper.Run(() => partyService.RefreshMyParty());
        }

        public async Task ResyncCharacter()
        {
            var data = await HttpCaller.PostAsync<object, SaveGameDTO>(
                $"{Configuration.CONNECTION_CONTROLLER}character/resync", new { });

            gameService.ConstructWorld(data);
            AsyncHelper.Run(() => partyService.RefreshMyParty());
        }

        public async Task CreateCharacter(
            string roomDefinitionId,
            string playerName,
            CharacterAppearanceModel appearance)
        {
            string Layer(AppearanceLayer layer) => appearance.LayerIDs[(int)layer] ?? string.Empty;

            var dto = new CreateCharacterDTO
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

            await HttpCaller.PostAsync<object, CreateCharacterDTO>(
                $"{Configuration.CONNECTION_CONTROLLER}character", dto);
        }

        public async Task UnloadCharacter()
        {
            await HttpCaller.PostAsync<object, VoidResponse>(
                $"{Configuration.CONNECTION_CONTROLLER}character/unload",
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