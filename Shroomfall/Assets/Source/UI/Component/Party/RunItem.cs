using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Source.UI.Component.Party
{
    public class RunItem : MonoBehaviour
    {
        #region Attributes
        [SerializeField] private UnityEngine.UI.Button button;
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text descriptionText;

        private string runId;
        private Action<string> onSelect;
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void Awake()
        {
            button.onClick.AddListener(() => onSelect?.Invoke(runId));
        }

        private void OnDestroy()
        {
            button.onClick.RemoveAllListeners();
        }

        public void Bind(
            string runId,
            Sprite icon,
            string name,
            string description,
            Action<string> onSelect)
        {
            this.runId = runId;
            this.onSelect = onSelect;
            if (icon != null)
                iconImage.sprite = icon;
            nameText.text = name;
            descriptionText.text = description;
        }

        public void SetInteractable(
            bool interactable)
        {
            button.interactable = interactable;
        }
        #endregion
    }
}
