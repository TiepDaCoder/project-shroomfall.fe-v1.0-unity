using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Assets.Source.UI.Component.Shared
{
    public class PointerEnterRelay : MonoBehaviour, IPointerEnterHandler
    {
        #region Attributes
        #endregion

        #region Properties
        public event Action OnEntered;
        #endregion

        #region Methods
        public void OnPointerEnter(PointerEventData eventData)
        {
            OnEntered?.Invoke();
        }
        #endregion
    }
}
