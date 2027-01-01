using System;
using System.Collections.Generic;
using UnityEngine;

namespace Assets.Source.Data
{
    [Serializable]
    public class EntityAsset
    {
        public string id;
        public Sprite icon;
        public AnimatorOverrideController animatorOverride;
        [Tooltip("Plants only: one picture per growing phase, in order, each shown equally long. The ripe plant uses the animator above.")]
        public Sprite[] growPhases;
    }

    [CreateAssetMenu(fileName = "EntityCatalog", menuName = "Data/Entity Catalog")]
    public class EntityCatalogSO : ScriptableObject
    {
        #region Attributes
        [SerializeField]
        private List<EntityAsset> entities;
        private Dictionary<string, EntityAsset> lookup;
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void OnEnable()
        {
            BuildLookup();
        }

        public bool TryGet(
            string id,
            out EntityAsset asset)
        {
            return lookup.TryGetValue(id, out asset);
        }

        public IReadOnlyList<EntityAsset> GetAll()
        {
            return entities;
        }

        private void BuildLookup()
        {
            lookup = new Dictionary<string, EntityAsset>();

            foreach (var entity in entities)
            {
                if (entity == null)
                    continue;

                if (string.IsNullOrEmpty(entity.id))
                    continue;

                lookup[entity.id] = entity;
            }
        }
        #endregion
    }
}