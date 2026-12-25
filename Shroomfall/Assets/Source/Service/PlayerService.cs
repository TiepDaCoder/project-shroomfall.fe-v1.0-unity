using Assets.Source.Core;
using Assets.Source.Enum;
using Assets.Source.UI.Model;
using Assets.Source.Utility;
using Contract;
using Contract.DTO.Feature.Game.Command;
using Contract.DTO.Feature.Game.Response;
using Contract.DTO.Feature.Party.Response;
using Contract.DTO.Runtime.EntityDomain;
using Contract.DTO.Runtime.EntityDomain.Component;
using Contract.DTO.Runtime.MetaDomain;
using Contract.Enum.EntityDomain;
using Contract.Enum.MetaDomain.Item;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace Assets.Source.Service
{
    public class PlayerService : IService
    {
        #region Attributes
        private NetworkService networkService;
        private InventoryService inventoryService;
        private UIService uiService;
        private GameService gameService;

        // Item instance id -> (start time, duration), filled by the server's cooldown messages
        private readonly Dictionary<string, (float start, float duration)> cooldowns = new();

        private readonly Dictionary<(string classId, TopPlayerType type), Task<List<TopPlayerDTO>>> topPlayerRequests = new();
        #endregion

        // One request brings every rank a TopPlayerView can show
        public const int TOP_PLAYER_RANKS = 3;

        #region Properties
        public bool IsInitialized { get; private set; } = false;
        public EntityInstanceDTO Runtime { get; private set; }

        public event Action OnCharacteristicSync;
        public event Action OnEffectSync;
        public event Action OnEconomicSync;
        public event Action<bool> OnQuestProgressSync;
        public event Action OnOwnershipSync;
        #endregion

        public PlayerService() { }

        #region Methods
        public Task InitializeAsync()
        {
            networkService = ServiceProvider.Get<NetworkService>();
            inventoryService = ServiceProvider.Get<InventoryService>();
            uiService = ServiceProvider.Get<UIService>();
            gameService = ServiceProvider.Get<GameService>();

            IsInitialized = true;
            return Task.CompletedTask;
        }

        public Task ShutdownAsync()
        {
            return Task.CompletedTask;
        }

        public void LoadPlayerData(
            EntityInstanceDTO runtime)
        {
            Runtime = runtime;
            inventoryService.SyncInventory();
            OnCharacteristicSync?.Invoke();
            OnEffectSync?.Invoke();
            OnEconomicSync?.Invoke();
            OnQuestProgressSync?.Invoke(false);
            OnOwnershipSync?.Invoke();
        }

        public void UnloadPlayerData()
        {
            Runtime = null;
            OnOwnershipSync?.Invoke();
        }

        #region Senders
        public async Task MoveAsync(
            Vector2 direction)
        {
            var dto = new MoveDTO
            {
                X = direction.x,
                Y = direction.y
            };

            await networkService.Send(NetworkMethod.Move, dto);
        }

        public async Task UpdateAppearanceAsync(
            CharacterAppearanceModel appearance)
        {
            string Layer(AppearanceLayer layer) => appearance.LayerIDs[(int)layer] ?? string.Empty;

            var dto = new UpdatePlayerAppearanceDTO
            {
                SkinColor = ColorHelper.ToHSV(appearance.SkinColor),
                HairID = Layer(AppearanceLayer.Hair),
                ShirtID = Layer(AppearanceLayer.Shirt),
                PantID = Layer(AppearanceLayer.Pant),
                ShoeID = Layer(AppearanceLayer.Shoe),
                AccessoryID = Layer(AppearanceLayer.Accessory),
            };

            await HttpCaller.PutAsync<UpdatePlayerAppearanceDTO, VoidResponse>(
                $"{Configuration.GAME_CONTROLLER}appearance", dto);
        }

        public async Task UpdateOwnershipAsync(
            string name,
            DateTime birthDate,
            Gender gender)
        {
            var dto = new UpdatePlayerOwnershipDTO
            {
                Name = name,
                BirthDate = birthDate,
                Gender = gender,
            };

            await HttpCaller.PutAsync<UpdatePlayerOwnershipDTO, VoidResponse>(
                $"{Configuration.GAME_CONTROLLER}ownership", dto);
        }

        // Views loading together share the request still in flight; a later load asks again
        public Task<List<TopPlayerDTO>> FetchTopPlayersAsync(
            string classId,
            TopPlayerType type)
        {
            var key = (classId ?? string.Empty, type);
            if (!topPlayerRequests.TryGetValue(key, out var request) || request.IsCompleted)
            {
                request = HttpCaller.GetAsync<List<TopPlayerDTO>>(
                    $"{Configuration.GAME_CONTROLLER}top-players?playerDefinitionID={Uri.EscapeDataString(key.Item1)}&type={type}&count={TOP_PLAYER_RANKS}");
                topPlayerRequests[key] = request;
            }

            return request;
        }

        public async Task ReportPlayerAsync(
            string targetPlayerInstanceId,
            string description,
            byte[] image)
        {
            using var form = new System.Net.Http.MultipartFormDataContent
            {
                { new System.Net.Http.StringContent(targetPlayerInstanceId), "targetPlayerInstanceId" },
                { new System.Net.Http.StringContent(description ?? string.Empty), "description" },
            };

            var imageContent = new System.Net.Http.ByteArrayContent(image);
            imageContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
            form.Add(imageContent, "image", "report.jpg");

            await HttpCaller.PostFormAsync<VoidResponse>(Configuration.REPORT_CONTROLLER, form);
        }
        #endregion

        #region Receivers
        public void OnPlayerCharacteristicSync(
            CharacteristicInstanceDTO dto)
        {
            CoroutineRunner.Instance.Schedule(() =>
            {
                if (Runtime == null || dto == null)
                    return;

                var existingComp = Runtime.Components
                    .OfType<CharacteristicInstanceDTO>()
                    .FirstOrDefault();

                if (existingComp != null)
                {
                    // Update properties directly
                    existingComp.Cores = dto.Cores ?? new List<AttributeValueInstanceDTO>();
                    existingComp.Vitals = dto.Vitals ?? new List<AttributeValueInstanceDTO>();
                    existingComp.CurrentLevel = dto.CurrentLevel;
                    existingComp.Experience = dto.Experience;
                }
                else
                {
                    Runtime.Components.Add(dto);
                }

                OnCharacteristicSync?.Invoke();
            });
        }

        public void OnExperienceChanged(
            ExperienceChangedDTO dto)
        {
            CoroutineRunner.Instance.Schedule(() =>
            {
                if (Runtime == null || dto == null || Runtime.Id != dto.EntityInstanceID)
                    return;

                var characteristic = Runtime.Components?.OfType<CharacteristicInstanceDTO>().FirstOrDefault();
                if (characteristic == null)
                    return;

                characteristic.Experience = dto.Experience;
                characteristic.CurrentLevel = dto.Level;
                OnCharacteristicSync?.Invoke();

                if (dto.LeveledUp)
                    uiService.ShowToast(ToastType.Information, string.Format(
                        ServiceProvider.Get<LocalizeService>().Get("player.level-up"), dto.Level));
            });
        }

        public void OnPlayerEffectSync(
            EffectContainerInstanceDTO dto)
        {
            CoroutineRunner.Instance.Schedule(() =>
            {
                if (Runtime?.Components == null || dto == null)
                    return;

                // Server sends the whole container, so replace it
                Runtime.Components.RemoveAll(c => c is EffectContainerInstanceDTO);
                Runtime.Components.Add(dto);

                OnEffectSync?.Invoke();
            });
        }

        public void OnInventoryItemChanged(
            InventoryItemChangedDTO dto)
        {
            CoroutineRunner.Instance.Schedule(() =>
            {
                if (Runtime == null || dto?.Item == null)
                    return;

                var inventory = Runtime.Components.OfType<InventoryInstanceDTO>().FirstOrDefault();
                if (inventory == null)
                    return;

                ItemInstanceDTO affectedItem = null;
                switch (dto.EventType)
                {
                    case ItemInventorySyncEvent.Added:
                        if (!inventory.Items.Any(i => i.ID == dto.Item.ID))
                            inventory.Items.Add(dto.Item);

                        affectedItem = dto.Item;
                        break;

                    case ItemInventorySyncEvent.Updated:
                        var existingItem = inventory.Items.FirstOrDefault(i => i.ID == dto.Item.ID);
                        if (existingItem == null)
                            return;

                        existingItem.DefinitionID = dto.Item.DefinitionID;
                        existingItem.Amount = dto.Item.Amount;
                        existingItem.Quality = dto.Item.Quality;
                        existingItem.Durability = dto.Item.Durability;
                        existingItem.EquippedSlot = dto.Item.EquippedSlot;

                        affectedItem = existingItem;
                        break;

                    case ItemInventorySyncEvent.Removed:
                        inventory.Items.RemoveAll(i => i != null && i.ID == dto.Item.ID);
                        affectedItem = dto.Item;
                        break;
                }

                if (affectedItem != null)
                {
                    inventoryService.SyncInventory();
                    ServiceProvider.Get<TutorialService>().CheckStep();
                }
            });
        }

        public void OnItemCooldownStarted(
            ItemCooldownStartedDTO dto)
        {
            CoroutineRunner.Instance.Schedule(() =>
            {
                if (dto == null || string.IsNullOrEmpty(dto.ItemInstanceID) || dto.Duration <= 0f)
                    return;

                cooldowns[dto.ItemInstanceID] = (Time.unscaledTime, dto.Duration);
            });
        }

        // 1 right after use, falling to 0 when the item is ready again
        public float GetCooldownFraction(
            string itemInstanceId)
        {
            if (itemInstanceId == null || !cooldowns.TryGetValue(itemInstanceId, out var cooldown))
                return 0f;

            float remaining = cooldown.duration - (Time.unscaledTime - cooldown.start);
            if (remaining <= 0f)
            {
                cooldowns.Remove(itemInstanceId);
                return 0f;
            }

            return remaining / cooldown.duration;
        }

        public void OnInventoryCleared()
        {
            CoroutineRunner.Instance.Schedule(() =>
            {
                if (Runtime == null)
                    return;

                var inventory = Runtime.Components?.OfType<InventoryInstanceDTO>().FirstOrDefault();
                if (inventory?.Items == null || inventory.Items.Count == 0)
                    return;

                inventory.Items.Clear();
                inventoryService.SyncInventory();
            });
        }


        public void OnVitalChanged(
            EntityVitalChangedDTO dto)
        {
            CoroutineRunner.Instance.Schedule(() =>
            {
                if (Runtime == null || dto == null)
                    return;

                // Only handle the local player's vital changes.
                if (Runtime.Id != dto.EntityInstanceID)
                    return;

                var characteristic = Runtime.Components?.OfType<CharacteristicInstanceDTO>().FirstOrDefault();
                if (characteristic == null)
                    return;

                var attribute = characteristic.Vitals?.FirstOrDefault(x => x.AttributeType == dto.AttributeType);
                if (attribute == null)
                    return;

                // Update the runtime value.
                attribute.Value = dto.NewValue;

                // Notify HUD subscribers.
                OnCharacteristicSync?.Invoke();
            });
        }

        public void OnEconomicUpdated(
            EconomicUpdateDTO dto)
        {
            CoroutineRunner.Instance.Schedule(() =>
            {
                if (Runtime?.Components == null || dto == null)
                    return;

                var economic = Runtime.Components.OfType<EconomicInstanceDTO>().FirstOrDefault();
                if (economic != null)
                    economic.CurrentMoney = dto.CurrentMoney;
                else
                    Runtime.Components.Add(new EconomicInstanceDTO { CurrentMoney = dto.CurrentMoney });

                OnEconomicSync?.Invoke();
            });
        }

        public void OnPlayerBanned(
            string reason)
        {
            CoroutineRunner.Instance.Schedule(() =>
            {
                uiService.SetState(UIState.MainMenu);
                uiService.ShowBanned(reason);
                gameService.End();
            });
        }

        public void OnQuestProgressUpdated(
            QuestProgressInstanceDTO dto)
        {
            CoroutineRunner.Instance.Schedule(() =>
            {
                if (Runtime?.Components == null || dto == null)
                    return;

                // Server sends the whole component, so replace it
                Runtime.Components.RemoveAll(c => c is QuestProgressInstanceDTO);
                Runtime.Components.Add(dto);

                OnQuestProgressSync?.Invoke(true);
            });
        }
        #endregion
        #endregion
    }
}