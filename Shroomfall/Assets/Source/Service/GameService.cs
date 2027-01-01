using Assets.Source.Core;
using Assets.Source.Enum;
using Assets.Source.Utility;
using Assets.Source.Utility.Map;
using Contract.DTO.Feature.Connection.Response;
using Contract.DTO.Runtime.EntityDomain;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Assets.Source.Service
{
    public class GameService : IService
    {
        #region Attributes
        private UIService uiService;
        private PlayerService playerService;
        private EntityService entityService;
        private DefinitionService definitionService;
        private NetworkService networkService;
        private TutorialService tutorialService;

        private WorldBuilder worldBuilder;
        #endregion

        #region Properties
        public bool IsInitialized { get; private set; } = false;
        public string CurrentRoomId { get; private set; }
        public string CurrentRoomSpatialId { get; private set; }
        #endregion

        public GameService(
            WorldBuilder worldBuilder)
        {
            this.worldBuilder = worldBuilder;
        }

        #region Methods
        public Task InitializeAsync()
        {
            uiService = ServiceProvider.Get<UIService>();
            playerService = ServiceProvider.Get<PlayerService>();
            entityService = ServiceProvider.Get<EntityService>();
            definitionService = ServiceProvider.Get<DefinitionService>();
            networkService = ServiceProvider.Get<NetworkService>();
            tutorialService = ServiceProvider.Get<TutorialService>();

            IsInitialized = true;
            return Task.CompletedTask;
        }

        public Task ShutdownAsync()
        {
            return Task.CompletedTask;
        }

        #region App
        public void StartApplication()
        {
            SceneManager.LoadScene($"{Configuration.INTRODUCTION_SCENE}");
            uiService.SetState(UIState.Introduction);
        }

        public async Task CloseApplication()
        {
            await ServiceProvider.ShutdownAll();

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
                UnityEngine.Application.Quit(); 
#endif
        }
        #endregion

        #region Authentication & Character
        public void Start()
        {
            AsyncHelper.Run(uiService, async () =>
            {
                await networkService.ConnectAsync();
                await definitionService.RefreshDefinitions();
                uiService.SetState(UIState.ListCharacter);
            });
        }

        public async Task ReturnToCharacterList()
        {
            DestructWorld();
            await networkService.DisconnectAsync();
            await networkService.ConnectAsync();
            uiService.SetState(UIState.ListCharacter);
        }

        public void End()
        {
            DestructWorld();

            AsyncHelper.Run(uiService, async () =>
            {
                await networkService.DisconnectAsync();
            });
        }
        #endregion

        #region World
        public void DestructWorld()
        {
            CloseMap();
            playerService.UnloadPlayerData();
            entityService.UnloadEntitiesData();
            worldBuilder.UnloadRoom();

            // LocalView only ever moves X/Y to follow the player, Z stays as authored in the scene
            if (Camera.main != null)
                Camera.main.transform.position = new Vector3(0f, 0f, Camera.main.transform.position.z);
        }

        public void ConstructWorld(
            SaveGameDTO saveGame)
        {
            CloseMap();
            playerService.UnloadPlayerData();
            playerService.LoadPlayerData(saveGame.PlayerData);

            var entities = new List<EntityInstanceDTO>(saveGame.RoomData.Entities)
            {
                saveGame.PlayerData
            };

            entityService.UnloadEntitiesData();
            entityService.LoadEntitiesData(entities);
            uiService.SetState(UIState.HUD);

            CurrentRoomId = saveGame.RoomData.Room.DefinitionID;
            CurrentRoomSpatialId = saveGame.RoomData.Room.Id;
            worldBuilder.LoadRoom(CurrentRoomId);

            tutorialService.CheckStep();
        }

        // Before the room changes, so the next room starts from the normal camera size
        private void CloseMap()
        {
            if (uiService.IsMapOpen)
                uiService.ToggleMap();
        }
        #endregion

        #region Senders
        #endregion

        #region Receivers
        #endregion
        #endregion
    }
}