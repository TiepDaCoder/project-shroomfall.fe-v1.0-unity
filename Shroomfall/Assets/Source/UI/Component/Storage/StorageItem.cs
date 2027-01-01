using Assets.Source.Data;
using Contract.DTO.Runtime.MetaDomain;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Source.UI.Component.Storage
{
    public class StorageItem : MonoBehaviour
    {
        #region Attributes
        [Header("References")]
        [SerializeField] private UnityEngine.UI.Button button;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text amountText;

        [Header("Data")]
        [SerializeField] private ItemCatalogSO itemCatalog;
        #endregion

        #region Properties
        #endregion

        #region Methods
        public void Render(
            ItemInstanceDTO item,
            Action<string> onClick)
        {
            icon.sprite = itemCatalog.TryGet(item.DefinitionID, out ItemAsset asset) ? asset.icon : null;
            amountText.text = item.Amount.ToString();
            button.onClick.AddListener(() => onClick(item.ID));
        }

        public void SetInteractable(
            bool interactable)
        {
            button.interactable = interactable;
        }
        #endregion
    }
}
