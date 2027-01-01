using Assets.Source.Core;
using Assets.Source.Utility;
using Contract;
using Contract.DTO.Feature.Game.Command;
using Contract.DTO.Feature.Game.Response;
using Contract.DTO.Runtime.EntityDomain.Component;
using Contract.DTO.Runtime.MetaDomain;
using Contract.Enum.EntityDomain;
using Contract.Enum.MetaDomain.Effect;
using Contract.Enum.MetaDomain.Item;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Assets.Source.Service
{
    public class InventoryService : IService
    {
        #region Attributes
        private const int MAX_INVENTORY_SLOTS = 96;
        public const string ENERGY_POTION_ID = "potion-energy";
        private PlayerService playerService;
        private TutorialService tutorialService;
        private NetworkService networkService;
        private DefinitionService definitionService;
        private EntityService entityService;
        private readonly HashSet<string> itemsInUse = new();
        #endregion

        #region Properties
        public bool IsInitialized { get; private set; } = false;
        public string SelectedItemID { get; private set; }
        public ItemInstanceDTO[] IndexedInventory { get; private set; } = new ItemInstanceDTO[MAX_INVENTORY_SLOTS];

        public event Action OnChanged;
        public event Action<string> OnSelectedItemChanged;
        #endregion

        public InventoryService() { }

        #region Methods
        public Task InitializeAsync()
        {
            playerService = ServiceProvider.Get<PlayerService>();
            tutorialService = ServiceProvider.Get<TutorialService>();
            networkService = ServiceProvider.Get<NetworkService>();
            definitionService = ServiceProvider.Get<DefinitionService>();
            entityService = ServiceProvider.Get<EntityService>();

            IsInitialized = true;
            return Task.CompletedTask;
        }

        public Task ShutdownAsync()
        {
            return Task.CompletedTask;
        }

        public void SyncInventory()
        {
            ReindexInventory();
            OnChanged?.Invoke();
        }

        public bool HasItem(
            Func<string, bool> matchesDefinitionId)
        {
            return IndexedInventory.Any(x => x?.DefinitionID != null && matchesDefinitionId(x.DefinitionID));
        }

        public ItemInstanceDTO GetInventoryItem(
            int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= MAX_INVENTORY_SLOTS)
                return null;

            return IndexedInventory[slotIndex];
        }

        public void SwapInventorySlots(
            int fromIndex,
            int toIndex)
        {
            if (fromIndex == toIndex)
                return;

            if (fromIndex < 0 || fromIndex >= MAX_INVENTORY_SLOTS || toIndex < 0 || toIndex >= MAX_INVENTORY_SLOTS)
                return;

            // Simple local swap in the array view until backend handles slot positions
            var temp = IndexedInventory[fromIndex];
            IndexedInventory[fromIndex] = IndexedInventory[toIndex];
            IndexedInventory[toIndex] = temp;

            OnChanged?.Invoke();
        }

        // Keeps the player's slot layout: known items stay in their slot (refreshed), gone items free their slot,
        // new items fill the first empty slot.
        private void ReindexInventory()
        {
            var inventory = playerService.Runtime?.Components?.OfType<InventoryInstanceDTO>().FirstOrDefault();
            if (inventory?.Items == null)
            {
                Array.Clear(IndexedInventory, 0, IndexedInventory.Length);
                return;
            }

            var incoming = inventory.Items.Where(x => x?.ID != null).GroupBy(x => x.ID).ToDictionary(g => g.Key, g => g.First());

            for (int i = 0; i < MAX_INVENTORY_SLOTS; i++)
            {
                var current = IndexedInventory[i];
                if (current?.ID == null)
                {
                    IndexedInventory[i] = null;
                    continue;
                }

                if (incoming.TryGetValue(current.ID, out var updated))
                {
                    IndexedInventory[i] = updated;
                    incoming.Remove(current.ID);
                }
                else
                {
                    IndexedInventory[i] = null;
                }
            }

            // iterate the server list (not the dictionary) so new items keep the server's order
            int slot = 0;
            foreach (var item in inventory.Items)
            {
                if (item?.ID == null || !incoming.Remove(item.ID))
                    continue;

                while (slot < MAX_INVENTORY_SLOTS && IndexedInventory[slot] != null)
                    slot++;

                if (slot >= MAX_INVENTORY_SLOTS)
                    break;

                IndexedInventory[slot] = item;
            }
        }

        public void SetSelectedItem(
            string itemInstanceID)
        {
            SelectedItemID = itemInstanceID;
            if (string.IsNullOrEmpty(itemInstanceID))
            {
                OnSelectedItemChanged?.Invoke(null);
                return;
            }

            var item = IndexedInventory.FirstOrDefault(x => x?.ID == itemInstanceID);
            if (item == null)
            {
                SelectedItemID = null;
                OnSelectedItemChanged?.Invoke(null);
                return;
            }

            OnSelectedItemChanged?.Invoke(item.DefinitionID);
        }

        private void ShowEnoughEnergy()
        {
            var characteristic = playerService.Runtime?.Components?.OfType<CharacteristicInstanceDTO>().FirstOrDefault();
            if (characteristic == null)
                return;

            float energy = characteristic.Vitals.FirstOrDefault(x => x.AttributeType == AttributeType.Energy).Value;
            if (energy <= 0f)
            {
                var uiService = ServiceProvider.Get<UIService>();
                uiService.ShowCursorMessage("cursor-message.not-enough-energy", Mouse.current.position.ReadValue());
            }
        }
        #region Senders
        public async Task CraftItem(
            string itemDefinitionId)
        {
            if (string.IsNullOrEmpty(itemDefinitionId))
                return;

            var dto = new CraftItemDTO
            {
                ItemDefinitionID = itemDefinitionId,
            };

            await HttpCaller.PostAsync<CraftItemDTO, VoidResponse>(
                $"{Configuration.GAME_CONTROLLER}craft-item", dto);
        }

        public async Task BuyItem(
            string itemDefinitionId)
        {
            if (string.IsNullOrEmpty(itemDefinitionId))
                return;

            var dto = new BuyItemDTO
            {
                ItemDefinitionID = itemDefinitionId,
            };

            await HttpCaller.PostAsync<BuyItemDTO, VoidResponse>(
                $"{Configuration.GAME_CONTROLLER}buy-item", dto);

            await tutorialService.CompleteStep(TutorialStep.BuyItem);
        }

        public async Task SellItem(
            string itemInstanceId)
        {
            if (string.IsNullOrEmpty(itemInstanceId))
                return;

            var dto = new SellItemDTO
            {
                ItemInstanceID = itemInstanceId,
            };

            await HttpCaller.PostAsync<SellItemDTO, VoidResponse>(
                $"{Configuration.GAME_CONTROLLER}sell-item", dto);

            await tutorialService.CompleteStep(TutorialStep.SellItem);
        }

        // Inventory and diamond changes arrive through their own updates, not in this response
        public async Task<StorageDTO> UseStorage(
            StorageAction action,
            string itemInstanceId = null)
        {
            var dto = new UseStorageDTO
            {
                Action = action,
                ItemInstanceID = itemInstanceId,
            };

            return await HttpCaller.PostAsync<UseStorageDTO, StorageDTO>(
                $"{Configuration.GAME_CONTROLLER}storage", dto);
        }

        public async Task DestroyWorldObject(
            string entityInstanceId)
        {
            if (string.IsNullOrEmpty(entityInstanceId))
                return;

            await HttpCaller.PostAsync<object, VoidResponse>(
                $"{Configuration.GAME_CONTROLLER}destroy-world-object/{entityInstanceId}", new { });
        }

        public async Task DropItem(
            string itemInstanceId)
        {
            if (string.IsNullOrEmpty(itemInstanceId))
                return;

            var dto = new DropItemDTO
            {
                ItemInstanceID = itemInstanceId,
            };

            await HttpCaller.PostAsync<DropItemDTO, VoidResponse>(
                $"{Configuration.GAME_CONTROLLER}drop-item", dto);
        }

        public async Task UseItem(
            Vector2 targetDirection)
        {
            string itemId = SelectedItemID;

            if (!networkService.IsConnected)
                return;

            // Drop clicks the server would refuse: spammed requests queue up and the late ones fire after the cooldown
            if (playerService.GetCooldownFraction(itemId) > 0f || itemsInUse.Contains(itemId))
                return;

            ShowEnoughEnergy();

            if (string.IsNullOrEmpty(itemId))
                return;

            itemsInUse.Add(itemId);
            try
            {
                PlayUseAction(itemId);
                await CompletePotionStep(itemId);

                var dto = new UseItemDTO
                {
                    ItemInstanceID = itemId,
                    ItemUsageAction = ItemUsageAction.Use,
                    UnequippedSlot = null,
                    TargetPositionX = targetDirection.x,
                    TargetPositionY = targetDirection.y
                };

                await networkService.SendOnce(NetworkMethod.UseItem, dto);
            }
            finally
            {
                itemsInUse.Remove(itemId);
            }
        }

        public async Task UseEquipmentItem(
            string itemInstanceId,
            EquipmentSlot? unequippedSlot)
        {
            if (!networkService.IsConnected)
                return;

            ShowEnoughEnergy();

            if (string.IsNullOrEmpty(itemInstanceId))
                return;

            await CompletePotionStep(itemInstanceId);

            var dto = new UseItemDTO
            {
                ItemInstanceID = itemInstanceId,
                ItemUsageAction = unequippedSlot != null ? ItemUsageAction.Unequip : ItemUsageAction.Use,
                UnequippedSlot = unequippedSlot,
                TargetPositionX = 0f,
                TargetPositionY = 0f
            };

            await networkService.SendOnce(NetworkMethod.UseItem, dto);
        }

        // Shows the swing right away; the server plays it for the same uses (EntityTrigger.ApplyItemAction) and still decides the hit
        private void PlayUseAction(
            string itemInstanceId)
        {
            var item = IndexedInventory.FirstOrDefault(x => x?.ID == itemInstanceId);
            var action = item == null ? null : definitionService.GetItemDefinition(item.DefinitionID)?.TriggeredAction;
            var health = playerService.Runtime?.Components?.OfType<CharacteristicInstanceDTO>().FirstOrDefault()
                ?.Vitals?.FirstOrDefault(x => x.AttributeType == AttributeType.Health);

            // A downed player can't use items
            if (action == null || health == null || health.Value <= 0f)
                return;

            entityService.PredictAction(playerService.Runtime.Id, item.DefinitionID, action.Value);
        }

        private async Task CompletePotionStep(
            string itemInstanceId)
        {
            if (IndexedInventory.FirstOrDefault(x => x?.ID == itemInstanceId)?.DefinitionID != ENERGY_POTION_ID)
                return;

            await tutorialService.CompleteStep(TutorialStep.UseEnergyPotion);
        }
        #endregion

        #region Receivers
        #endregion
        #endregion
    }
}