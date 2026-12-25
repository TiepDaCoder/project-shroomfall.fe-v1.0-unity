using UnityEngine;

namespace Assets.Source.Data
{
    [System.Serializable]
    public class DialoguePage
    {
        public Sprite image;
        public string[] lineKeys;
    }

    [CreateAssetMenu(fileName = "Dialogue", menuName = "Data/Dialogue")]
    public class DialogueSO : ScriptableObject
    {
        #region Attributes
        public string speakerNameKey;
        public Sprite speakerSprite;
        public DialoguePage[] pages;
        [Tooltip("Plays right after this one, e.g. when another speaker answers")]
        public DialogueSO next;
        #endregion
    }
}
