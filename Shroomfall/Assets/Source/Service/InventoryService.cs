using Assets.Source.Core;
using Assets.Source.Utility;
using Contract.DTO.Feature.Game.Command;
using Contract.DTO.Runtime.EntityDomain.Component;
using Contract.DTO.Runtime.MetaDomain;
using Contract.Enum.EntityDomain;
using Contract.Enum.MetaDomain.Effect;
using Contract.Enum.MetaDomain.Item;
using System;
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
            ShowEnoughEnergy();

            if (string.IsNullOrEmpty(SelectedItemID))
                return;

            await CompletePotionStep(SelectedItemID);

            var dto = new UseItemDTO
            {
                ItemInstanceID = SelectedItemID,
                ItemUsageAction = ItemUsageAction.Use,
                UnequippedSlot = null,
                TargetPositionX = targetDirection.x,
                TargetPositionY = targetDirection.y
            };

            await HttpCaller.PostAsync<UseItemDTO, VoidResponse>(
                $"{Configuration.GAME_CONTROLLER}use-item", dto);
        }

        public async Task UseEquipmentItem(
            string itemInstanceId,
            EquipmentSlot? unequippedSlot)
        {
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

            await HttpCaller.PostAsync<UseItemDTO, VoidResponse>(
                $"{Configuration.GAME_CONTROLLER}use-item", dto);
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