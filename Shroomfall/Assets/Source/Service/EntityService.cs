using Assets.Source.Core;
using Assets.Source.Data;
using Assets.Source.Gameplay.Component.Input;
using Assets.Source.Gameplay.Component.Visual;
using Assets.Source.Gameplay.Factory;
using Assets.Source.Utility;
using Contract.DTO.Feature.Game.Response;
using Contract.DTO.Runtime.EntityDomain;
using Contract.DTO.Runtime.EntityDomain.Component;
using Contract.Enum.EntityDomain;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace Assets.Source.Service
{
    public class EntityService : IService
    {
        #region Attributes
        private Dictionary<string, EntityInstanceDTO> entities = new();
        private Dictionary<string, EntityView> entityViews = new();
        private readonly List<EntityView> dyingViews = new();

        private EntityFactory entityFactory;

        private EntityCatalogSO entityCatalog;
        private ItemCatalogSO itemCatalog;
        private AppearanceLayerCatalogSO appearanceLayerCatalog;
        private LocalView localPrefab;
        private EntityView entityPrefab;
        #endregion

        #region Properties
        public bool IsInitialized { get; private set; } = false;
        public AppearanceLayerCatalogSO AppearanceLayerCatalog => appearanceLayerCatalog;

        public event Action<EntityVitalChangedDTO, Vector2> OnVitalChanged;
        #endregion

        public EntityService(
            EntityCatalogSO entityCatalog,
            ItemCatalogSO itemCatalog,
            AppearanceLayerCatalogSO appearanceLayerCatalog,
            LocalView localPrefab,
            EntityView entityPrefab)
        {
            this.entityCatalog = entityCatalog;
            this.itemCatalog = itemCatalog;
            this.appearanceLayerCatalog = appearanceLayerCatalog;
            this.localPrefab = localPrefab;
            this.entityPrefab = entityPrefab;
        }

        #region Methods
        public Task InitializeAsync()
        {
            var playerService = ServiceProvider.Get<PlayerService>();

            entityFactory = new EntityFactory(playerService, entityCatalog, appearanceLayerCatalog, localPrefab, entityPrefab);

            IsInitialized = true;
            return Task.CompletedTask;
        }

        public Task ShutdownAsync()
        {
            return Task.CompletedTask;
        }

        public void LoadEntitiesData(
            IEnumerable<EntityInstanceDTO> entityList)
        {
            foreach (var entity in entityList)
                CreateEntity(entity, null);
        }

        public void UnloadEntitiesData()
        {
            foreach (var id in new List<string>(entities.Keys))
                DestroyEntity(id);

            foreach (var view in dyingViews)
                if (view != null)
                    GameObject.Destroy(view.gameObject);
            dyingViews.Clear();
        }

        private void CreateEntity(
            EntityInstanceDTO entity,
            Vector2? direction)
        {
            if (entity == null || string.IsNullOrEmpty(entity.Id))
                return;

            if (entities.ContainsKey(entity.Id))
                return;

            entities[entity.Id] = entity;
            var view = entityFactory.Create(entity, direction);
            entityViews[entity.Id] = view;
        }

        private void DestroyEntity(
            string id,
            bool playDead = false)
        {
            if (string.IsNullOrEmpty(id))
                return;

            // Players also despawn when they change room or leave, which is not a death
            if (playDead && entities.TryGetValue(id, out var entity))
                playDead = !entity.Components.OfType<OwnershipInstanceDTO>().Any();

            entities?.Remove(id);

            if (entityViews == null || !entityViews.TryGetValue(id, out var view))
                return;

            entityViews.Remove(id);

            if (view == null || view.gameObject == null)
                return;

            float deadDuration = playDead ? view.PlayDead() : 0f;
            if (deadDuration > 0f)
            {
                dyingViews.RemoveAll(v => v == null);
                dyingViews.Add(view);
            }

            GameObject.Destroy(view.gameObject, deadDuration);
        }

        private void UpdateEntityActed(
            EntityInstanceDTO entity,
            EntityActedDTO dto)
        {
            var transform = entity.Components.OfType<TransformInstanceDTO>().FirstOrDefault();
            if (transform == null)
                return;

            transform.Position.X = dto.X;
            transform.Position.Y = dto.Y;
            transform.FacingDirection = dto.Direction;
            transform.CurrentAction = dto.Action;
        }

        private void UpdateEntityAppearance(
            EntityInstanceDTO entity,
            EntityAppearanceChangedDTO dto)
        {
            var appearance = entity.Components.OfType<AppearanceInstanceDTO>().FirstOrDefault();
            if (appearance != null)
            {
                appearance.SkinID = dto.Appearance.SkinID;
                appearance.SkinColor = dto.Appearance.SkinColor;
                appearance.HairID = dto.Appearance.HairID;
                appearance.ShirtID = dto.Appearance.ShirtID;
                appearance.PantID = dto.Appearance.PantID;
                appearance.ShoeID = dto.Appearance.ShoeID;
                appearance.AccessoryID = dto.Appearance.AccessoryID;
                return;
            }

            entity.Components.Add(dto.Appearance);
        }

        private void UpdateEntityActedView(
            EntityActedDTO dto)
        {
            if (!entityViews.TryGetValue(dto.EntityInstanceID, out var view))
                return;

            if (!string.IsNullOrEmpty(dto.UsedItemDefinitionID))
            {
                if (itemCatalog.TryGet(dto.UsedItemDefinitionID, out var item))
                {
                    view.HoldItem(item);
                }
            }

            view.SetServerAction(dto.Action);
            view.SetDirection(dto.Direction);
            view.ApplyPosition(new Vector2(dto.X, dto.Y));

            if (dto.BeamReach.HasValue && view.TryGetComponent(out ProjectileView projectile))
                projectile.SetBeamReach(dto.BeamReach.Value);
        }

        private void UpdateEntityAppearanceView(
            EntityAppearanceChangedDTO dto)
        {
            if (!entityViews.TryGetValue(dto.EntityInstanceID, out var view))
                return;

            if (!entityCatalog.TryGet(dto.Appearance.SkinID, out var entity))
                return;

            view.ApplyAppearance(entity, ColorHelper.ToColor(dto.Appearance.SkinColor), null);
            view.ApplyLayers(ResolveLayers(dto.Appearance));
        }

        public AnimatorOverrideController[] ResolveLayers(
            AppearanceInstanceDTO appearance)
        {
            return appearanceLayerCatalog != null
                ? appearanceLayerCatalog.Resolve(AppearanceLayerCatalogSO.GetLayerIds(appearance))
                : new AnimatorOverrideController[AppearanceLayerCatalogSO.LayerCount];
        }

        private void UpdateEntityOwnership(
            EntityInstanceDTO entity,
            EntityOwnershipChangedDTO dto)
        {
            var ownership = entity.Components.OfType<OwnershipInstanceDTO>().FirstOrDefault();
            if (ownership != null)
            {
                ownership.Name = dto.Ownership.Name;
                ownership.BirthDate = dto.Ownership.BirthDate;
                ownership.Gender = dto.Ownership.Gender;
                return;
            }

            entity.Components.Add(dto.Ownership);
        }

        public void PredictAction(
            string entityInstanceId,
            string itemDefinitionId,
            EntityAction action)
        {
            var view = GetView(entityInstanceId);
            if (view == null)
                return;

            if (itemCatalog.TryGet(itemDefinitionId, out var item))
                view.HoldItem(item);

            view.PredictAction(action);
        }

        public EntityView GetView(
            string id)
        {
            return id != null && entityViews.TryGetValue(id, out var view) ? view : null;
        }

        public string FindPlayerAt(
            Vector2 worldPosition)
        {
            foreach (var (id, view) in entityViews)
            {
                if (view == null || !view.Contains(worldPosition))
                    continue;

                if (entities.TryGetValue(id, out var entity) && entity.Components.OfType<OwnershipInstanceDTO>().Any())
                    return id;
            }

            return null;
        }

        // Plants stand in the middle of their soil cell, where the seed preview also snaps to
        public string FindPlantAt(
            Vector2 cellCenter)
        {
            foreach (var (id, view) in entityViews)
                if (view != null && view.GetComponent<PlantView>() != null && Vector2.Distance(view.transform.position, cellCenter) < 0.1f)
                    return id;

            return null;
        }

        public bool HasCreatures()
        {
            var definitionService = ServiceProvider.Get<DefinitionService>();
            return entities.Values.Any(e => definitionService.GetEntityDefinition(e.DefinitionID)?.Type == EntityType.Creature);
        }

        public string FindWorldObjectAt(
            Vector2 worldPosition)
        {
            var definitionService = ServiceProvider.Get<DefinitionService>();

            foreach (var (id, view) in entityViews)
            {
                if (view == null || !view.Contains(worldPosition))
                    continue;

                if (entities.TryGetValue(id, out var entity)
                    && definitionService.GetEntityDefinition(entity.DefinitionID)?.Type == EntityType.WorldObject)
                    return id;
            }

            return null;
        }

        #region Senders
        #endregion

        #region Receivers
        public void OnEntitySpawned(
            EntitySpawnedDTO dto)
        {
            CoroutineRunner.Instance.Schedule(() =>
            {
                if (entities.ContainsKey(dto.EntityInstance.Id))
                    return;

                Vector2? direction = null;
                if (dto.Direction != null)
                    direction = new Vector2(dto.Direction.X, dto.Direction.Y);

                CreateEntity(dto.EntityInstance, direction);
            });
        }

        public void OnEntityDespawned(
            string id)
        {
            CoroutineRunner.Instance.Schedule(() =>
            {
                DestroyEntity(id, playDead: true);
                ServiceProvider.Get<TutorialService>().CheckStep();
            });
        }

        public void OnEntityActed(
            EntityActedDTO dto)
        {
            CoroutineRunner.Instance.Schedule(() =>
            {
                if (!entities.TryGetValue(dto.EntityInstanceID, out var entity))
                    return;

                UpdateEntityActed(entity, dto);
                UpdateEntityActedView(dto);
            });
        }

        public void OnEntityAppearanceChanged(
            EntityAppearanceChangedDTO dto)
        {
            CoroutineRunner.Instance.Schedule(() =>
            {
                if (!entities.TryGetValue(dto.EntityInstanceID, out var entity))
                    return;

                UpdateEntityAppearance(entity, dto);
                UpdateEntityAppearanceView(dto);
            });
        }

        public void OnEntityOwnershipChanged(
            EntityOwnershipChangedDTO dto)
        {
            CoroutineRunner.Instance.Schedule(() =>
            {
                if (!entities.TryGetValue(dto.EntityInstanceID, out var entity))
                    return;

                UpdateEntityOwnership(entity, dto);

                if (entityViews.TryGetValue(dto.EntityInstanceID, out var view))
                    view.SetName(dto.Ownership.Name);
            });
        }

        public void OnEntityVitalChanged(
            EntityVitalChangedDTO dto)
        {
            CoroutineRunner.Instance.Schedule(() =>
            {
                if (entityViews.TryGetValue(dto.EntityInstanceID, out var view) && view != null)
                    OnVitalChanged?.Invoke(dto, view.transform.position);
            });
        }
        #endregion
        #endregion
    }
}