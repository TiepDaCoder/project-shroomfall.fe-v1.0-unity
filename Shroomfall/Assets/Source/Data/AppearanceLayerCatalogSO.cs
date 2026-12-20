using Assets.Source.Enum;
using Contract.DTO.Runtime.EntityDomain.Component;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Assets.Source.Data
{
    [Serializable]
    public class AppearanceLayerAsset
    {
        public string id;
        public AppearanceLayer layer;
        public Sprite icon;
        public AnimatorOverrideController animatorOverride;
    }

    [CreateAssetMenu(fileName = "AppearanceLayerCatalog", menuName = "Data/Appearance Layer Catalog")]
    public class AppearanceLayerCatalogSO : ScriptableObject
    {
        #region Attributes
        public static readonly int LayerCount = System.Enum.GetValues(typeof(AppearanceLayer)).Length;

        [SerializeField]
        private List<AppearanceLayerAsset> layers = new();
        private Dictionary<string, AppearanceLayerAsset> lookup;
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
            out AppearanceLayerAsset asset)
        {
            asset = null;
            return !string.IsNullOrEmpty(id) && lookup.TryGetValue(id, out asset);
        }

        public IReadOnlyList<AppearanceLayerAsset> GetByLayer(
            AppearanceLayer layer)
        {
            return layers.Where(x => x != null && x.layer == layer && !string.IsNullOrEmpty(x.id)).ToList();
        }

        public AnimatorOverrideController[] Resolve(
            IReadOnlyList<string> layerIds)
        {
            var result = new AnimatorOverrideController[LayerCount];
            if (layerIds == null)
                return result;

            for (int i = 0; i < LayerCount && i < layerIds.Count; i++)
            {
                // An id saved under another layer is ignored, so a stale id cannot draw in the wrong slot
                if (TryGet(layerIds[i], out var asset) && (int)asset.layer == i)
                    result[i] = asset.animatorOverride;
            }

            return result;
        }

        public static string[] GetLayerIds(
            AppearanceInstanceDTO appearance)
        {
            var ids = new string[LayerCount];
            if (appearance == null)
                return ids;

            ids[(int)AppearanceLayer.Hair] = appearance.HairID;
            ids[(int)AppearanceLayer.Shirt] = appearance.ShirtID;
            ids[(int)AppearanceLayer.Pant] = appearance.PantID;
            ids[(int)AppearanceLayer.Shoe] = appearance.ShoeID;
            ids[(int)AppearanceLayer.Accessory] = appearance.AccessoryID;
            return ids;
        }

        private void BuildLookup()
        {
            lookup = new Dictionary<string, AppearanceLayerAsset>();

            foreach (var asset in layers)
            {
                if (asset == null || string.IsNullOrEmpty(asset.id))
                    continue;

                lookup[asset.id] = asset;
            }
        }
        #endregion
    }
}
