using Assets.Source.Core;
using Assets.Source.Utility;
using Contract;
using Contract.DTO.Runtime.EntityDomain.Component;
using Contract.Enum.EntityDomain;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Assets.Source.Service
{
    public class TutorialService : IService
    {
        #region Attributes
        private const string VILLAGE_ROOM_ID = "village";
        private const string GROCERY_ROOM_ID = "grocery";
        private const string MUSHROOM_ITEM_PREFIX = "mushroom-";

        private PlayerService playerService;
        private InventoryService inventoryService;
        private EntityService entityService;
        private GameService gameService;
        private UIService uiService;

        // Two steps can finish almost together; the server must receive them in order
        private readonly SemaphoreSlim sendGate = new(1, 1);

        private bool isDropInspected;
        #endregion

        #region Properties
        public bool IsInitialized { get; private set; } = false;

        public TutorialStep Step => Ownership?.TutorialStep ?? TutorialStep.Done;

        public event Action OnStepChanged;

        private OwnershipInstanceDTO Ownership =>  playerService.Runtime?.Components?.OfType<OwnershipInstanceDTO>().FirstOrDefault();
        #endregion

        public TutorialService() { }

        #region Methods
        public Task InitializeAsync()
        {
            playerService = ServiceProvider.Get<PlayerService>();
            inventoryService = ServiceProvider.Get<InventoryService>();
            entityService = ServiceProvider.Get<EntityService>();
            gameService = ServiceProvider.Get<GameService>();
            uiService = ServiceProvider.Get<UIService>();

            // Player Service
            playerService.OnOwnershipSync += () => OnStepChanged?.Invoke();

            // UI Service
            uiService.OnBackpackToggle += OnBackpackToggle;
            uiService.OnMapToggle += OnMapToggle;
            uiService.OnTravelBoardRequested += () => Complete(TutorialStep.VisitTravelBoard);

            IsInitialized = true;
            return Task.CompletedTask;
        }

        public Task ShutdownAsync()
        {
            return Task.CompletedTask;
        }

        public void CheckStep()
        {
            bool isFulfilled = Step switch
            {
                TutorialStep.DefeatEnemies => !entityService.HasCreatures(),
                TutorialStep.PickUpDrop => inventoryService.HasItem(IsMushroom),
                TutorialStep.UseEnergyPotion => !inventoryService.HasItem(id => id == InventoryService.ENERGY_POTION_ID),
                TutorialStep.VisitVillage => gameService.CurrentRoomId == VILLAGE_ROOM_ID,
                TutorialStep.VisitGrocery => gameService.CurrentRoomId == GROCERY_ROOM_ID,
                _ => false
            };

            if (isFulfilled)
                Complete(Step);
        }

        public void OnItemInspected(
            string itemDefinitionId)
        {
            if (uiService.IsBackpackOpen && IsMushroom(itemDefinitionId))
                isDropInspected = true;
        }

        private void OnBackpackToggle()
        {
            if (uiService.IsBackpackOpen)
            {
                isDropInspected = false;
                Complete(TutorialStep.ToggleInventory);
            }
            else if (isDropInspected)
                Complete(TutorialStep.InspectDrop);
        }

        private void OnMapToggle()
        {
            if (uiService.IsMapOpen && gameService.CurrentRoomId == VILLAGE_ROOM_ID)
                Complete(Step == TutorialStep.OpenMap ? TutorialStep.OpenMap : TutorialStep.OpenMapAgain);
        }

        private void Complete(
            TutorialStep step)
        {
            AsyncHelper.Run(() => CompleteStep(step));
        }

        private static bool IsMushroom(
            string itemDefinitionId)
        {
            return itemDefinitionId.StartsWith(MUSHROOM_ITEM_PREFIX);
        }

        #region Senders
        public async Task CompleteStep(
            TutorialStep step)
        {
            var ownership = Ownership;
            if (ownership == null || ownership.TutorialStep != step)
                return;

            // Move on locally right away so the next quest shows without waiting for the round trip
            Advance(ownership);

            await sendGate.WaitAsync();
            try
            {
                await HttpCaller.PostAsync<object, VoidResponse>(
                    $"{Configuration.GAME_CONTROLLER}tutorial/complete/{step}", new { });
            }
            finally
            {
                sendGate.Release();
            }

            CheckStep();
        }

        private void Advance(
            OwnershipInstanceDTO ownership)
        {
            ownership.TutorialStep++;
            OnStepChanged?.Invoke();
        }
        #endregion
        #endregion
    }
}
