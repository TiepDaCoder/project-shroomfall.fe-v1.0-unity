using System;
using System.Collections.Generic;
using UnityEngine;

namespace Assets.Source.Data
{
    [Serializable]
    public class EffectAsset
    {
        public string EffectID;
        public Sprite Icon;
    }

    [CreateAssetMenu(fileName = "EffectCatalog", menuName = "Data/Effect Catalog")]
    public class EffectCatalogSO : ScriptableObject
    {
        #region Attributes
        [SerializeField]
        private List<EffectAsset> effects;
        private Dictionary<string, Sprite> lookup;
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void OnEnable()
        {
            BuildLookup();
        }

        public bool TryGet(
            string effectId,
            out Sprite sprite)
        {
            sprite = null;
            return effectId != null && lookup.TryGetValue(effectId, out sprite) && sprite != null;
        }

        private void BuildLookup()
        {
            lookup = new Dictionary<string, Sprite>();
            if (effects == null)
                return;

            foreach (var effect in effects)
            {
                if (effect == null || string.IsNullOrWhiteSpace(effect.EffectID))
                    continue;

                lookup[effect.EffectID] = effect.Icon;
            }
        }
        #endregion
    }
}
