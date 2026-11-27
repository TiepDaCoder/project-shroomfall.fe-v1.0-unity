using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Assets.Source.UI.Component.Chat
{
    public class EmojiPicker : MonoBehaviour
    {
        #region Attributes
        [Header("Data")]
        [SerializeField] private TMP_SpriteAsset spriteAsset;

        [Header("References")]
        [SerializeField] private Transform content;
        [SerializeField] private UnityEngine.UI.Button emojiPrefab;

        private readonly List<UnityEngine.UI.Button> buttons = new();
        #endregion

        #region Properties
        public event Action<string> OnEmojiPicked;
        #endregion

        #region Methods
        private void Awake()
        {
            for (int i = 0; i < spriteAsset.spriteCharacterTable.Count; i++)
            {
                string tag = $"<sprite={i}>";

                var button = Instantiate(emojiPrefab, content);
                var label = button.GetComponentInChildren<TMP_Text>();
                label.spriteAsset = spriteAsset;
                label.text = tag;

                button.onClick.AddListener(() => OnEmojiPicked?.Invoke(tag));
                buttons.Add(button);
            }
        }

        private void OnDestroy()
        {
            foreach (var button in buttons)
                if (button != null)
                    button.onClick.RemoveAllListeners();
        }

        public void Toggle()
        {
            gameObject.SetActive(!gameObject.activeSelf);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }
        #endregion
    }
}