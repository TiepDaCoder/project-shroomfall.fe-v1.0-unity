using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Source.UI.Component.Party
{
    public class LevelItem : MonoBehaviour
    {
        #region Attributes
        [SerializeField] private UnityEngine.UI.Button button;
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text levelText;

        private int level;
        private bool unlocked;
        private Action<int> onSelect;
        #endregion

        #region Methods
        private void Awake()
        {
            button.onClick.AddListener(() => onSelect?.Invoke(level));
        }

        private void OnDestroy()
        {
            button.onClick.RemoveAllListeners();
        }

        public void Bind(
            int level,
            Sprite icon,
            bool unlocked,
            Action<int> onSelect)
        {
            this.level = level;
            this.onSelect = onSelect;
            this.unlocked = unlocked;
            iconImage.sprite = icon;
            levelText.text = level.ToString();
            button.interactable = unlocked;
        }

        public void SetInteractable(
            bool interactable)
        {
            button.interactable = interactable && unlocked;
        }
        #endregion
    }
}
