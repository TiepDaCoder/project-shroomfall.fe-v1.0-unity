using Assets.Source.Data;
using Contract.Enum.EntityDomain;
using UnityEngine;

namespace Assets.Source.UI.Model
{
    public class SessionEntryModel
    {
        public string SessionId;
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