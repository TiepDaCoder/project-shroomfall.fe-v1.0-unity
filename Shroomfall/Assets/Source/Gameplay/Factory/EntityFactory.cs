using Assets.Source.Data;
using Assets.Source.Gameplay.Component.Input;
using Assets.Source.Gameplay.Component.Visual;
using Assets.Source.Service;
using Assets.Source.Utility;
using Contract.DTO.Runtime.EntityDomain;
using Contract.DTO.Runtime.EntityDomain.Component;
using System.Linq;
using UnityEngine;

namespace Assets.Source.Gameplay.Factory
{
    public class EntityFactory
    {
        #region Attributes
        private readonly PlayerService playerService;
        private readonly EntityCatalogSO entityCatalog;
        private readonly AppearanceLayerCatalogSO appearanceLayerCatalog;
        private readonly LocalView localPrefab;
        private readonly EntityView entityPrefab;
        #endregion

        #region Properties
        #endregion

        public EntityFactory(
            PlayerService playerService,
            EntityCatalogSO entityCatalog,
            AppearanceLayerCatalogSO appearanceLayerCatalog,
            LocalView localPrefab,
            EntityView entityPrefab)
        {
            this.playerService = playerService;
            this.entityCatalog = entityCatalog;
            this.appearanceLayerCatalog = appearanceLayerCatalog;
            this.localPrefab = localPrefab;
            this.entityPrefab = entityPrefab;
        }

        #region Methods
        public EntityView Create(
            EntityInstanceDTO instance,
            Vector2? direction)
        {
            // Unpack Required Components
            var transformComp = instance.Components.OfType<TransformInstanceDTO>().FirstOrDefault();
            var appearanceComp = instance.Components.OfType<AppearanceInstanceDTO>().FirstOrDefault();
            var ownershipComp = instance.Components.OfType<OwnershipInstanceDTO>().FirstOrDefault();
            var collisionComp = instance.Components.OfType<CollisionInstanceDTO>().FirstOrDefault();
            var projectileComp = instance.Components.OfType<ProjectileInstanceDTO>().FirstOrDefault();
            var plantComp = instance.Components.OfType<PlantInstanceDTO>().FirstOrDefault();
            var localOwnership = playerService.Runtime?.Components.OfType<OwnershipInstanceDTO>().FirstOrDefault();

            // Projectiles that were already flying when we joined come without a spawn direction
            if (direction == null && projectileComp?.Direction != null)
                direction = new Vector2(projectileComp.Direction.X, projectileComp.Direction.Y);

            // Decide view to spawn
            EntityView view;

            bool isAuthorizedOwner = ownershipComp != null && localOwnership != null && ownershipComp.UserID == localOwnership.UserID;
            if (isAuthorizedOwner)
            {
                view = GameObject.Instantiate(localPrefab);
                view.name = $"LOCAL-VIEW.{instance.Id}-{instance.DefinitionID}";
            }
            else
            {
                view = GameObject.Instantiate(entityPrefab);
                view.name = $"{instance.Id}-{instance.DefinitionID}";
            }

            // Resolve entity asset
            if (!entityCatalog.TryGet(appearanceComp.SkinID, out var entity))
            {
                GameObject.Destroy(view.gameObject);
                return null;
            }

            view.Initialize(
                id: instance.Id,
                collision: collisionComp,
                startPosition: new Vector2(
                    transformComp.Position.X,
                    transformComp.Position.Y
                ),
                dir: transformComp.FacingDirection,
                action: transformComp.CurrentAction,
                entity: appearanceComp != null ? entity : null,
                color: appearanceComp != null
                    ? ColorHelper.ToColor(appearanceComp.SkinColor)
                    : Color.white,
                name: ownershipComp?.Name ?? string.Empty,
                direction: direction
            );

            if (appearanceLayerCatalog != null)
                view.ApplyLayers(appearanceLayerCatalog.Resolve(AppearanceLayerCatalogSO.GetLayerIds(appearanceComp)));

            if (projectileComp != null && (projectileComp.Velocity > 0f || projectileComp.BeamConfig != null))
                view.gameObject.AddComponent<ProjectileView>().Initialize(projectileComp, collisionComp, ColorHelper.ToColor(appearanceComp.SkinColor));

            if (plantComp != null)
                view.InitializePlant(plantComp, entity.growPhases);

            return view;
        }
        #endregion
    }
}