using Assets.Source.UI.Model;
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Assets.Source.UI.Component.Button
{
    public class ImageButton : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerClickHandler
    {
        #region Attributes
        [SerializeField] private Image icon;
        [SerializeField] private ButtonHoverFX hoverFX;

        private bool interactable = true;
        #endregion

        #region Properties
        public string Id { get; private set; }

        public event Action<string> OnClicked;
        // Id on enter, null on exit
        public event Action<string> OnHovered;
        #endregion

        #region Methods
        public void Bind(IconModel model)
        {
            Id = model.Id;
            icon.sprite = model.Icon;

            if (icon.sprite != null)
                icon.sprite.texture.filterMode = FilterMode.Point;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!interactable)
                return;

            hoverFX.Hover(true);
            OnHovered?.Invoke(Id);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hoverFX.Hover(false);
            OnHovered?.Invoke(null);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!interactable)
                return;

            OnClicked?.Invoke(Id);
        }

        public void SetInteractable(bool value)
        {
            interactable = value;
        }
        #endregion
    }
}