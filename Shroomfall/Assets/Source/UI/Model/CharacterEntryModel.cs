using Assets.Source.Data;
using Contract.Enum.EntityDomain;
using UnityEngine;

namespace Assets.Source.UI.Model
{
    public class CharacterEntryModel
    {
        public string CharacterId;
        public EntityAsset Entity;
        public Color SkinColor;
        public AnimatorOverrideController[] Layers;
        public string PlayerName;
        public string ClassName;
        public string CreatedText;
        public string SavedText;
        public bool IsNew;
        public TutorialStep TutorialStep;
    }
}