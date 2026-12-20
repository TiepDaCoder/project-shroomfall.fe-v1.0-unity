using Assets.Source.Data;
using UnityEngine;

namespace Assets.Source.UI.Model
{
    public class CharacterAppearanceModel
    {
        #region Attributes
        public string SkinID;
        public Color SkinColor;
        public string[] LayerIDs = new string[AppearanceLayerCatalogSO.LayerCount];
        #endregion

        #region Properties
        #endregion

        #region Methods
        public CharacterAppearanceModel Clone()
        {
            var clone = (CharacterAppearanceModel)MemberwiseClone();
            clone.LayerIDs = (string[])LayerIDs.Clone();
            return clone;
        }
        #endregion
    }
}