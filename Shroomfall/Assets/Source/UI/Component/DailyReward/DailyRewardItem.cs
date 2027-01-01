using Assets.Source.Data;
using Contract.DTO.Definition.MetaDomain;
using Contract.Enum.MetaDomain.Currency;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Source.UI.Component.DailyReward
{
    public class DailyRewardItem : MonoBehaviour
    {
        #region Attributes
        [Header("References")]
        [SerializeField] private TMP_Text dayText;
        [SerializeField] private TMP_Text amountText;
        [SerializeField] private Image currencyIcon;
        [SerializeField] private Image itemIcon;
        [SerializeField] private TMP_Text itemAmountText;
        [SerializeField] private GameObject nextHighlight;

        [Header("Currency Images")]
        [SerializeField] private Sprite coinImage;
        [SerializeField] private Sprite diamondImage;

        [Header("Data")]
        [SerializeField] private ItemCatalogSO itemCatalog;
        #endregion

        #region Properties
        #endregion

        #region Methods
        public void Render(
            DailyRewardDefinitionDTO reward,
            bool isNext)
        {
            dayText.text = reward.Day.ToString();

            bool hasCurrency = reward.Amount > 0;
            amountText.gameObject.SetActive(hasCurrency);
            currencyIcon.gameObject.SetActive(hasCurrency);
            amountText.text = $"{reward.Amount:N0}";
            currencyIcon.sprite = reward.Currency == CurrencyType.Diamond ? diamondImage : coinImage;

            bool hasItem = !string.IsNullOrEmpty(reward.ItemDefinitionID);
            itemIcon.gameObject.SetActive(hasItem);
            itemAmountText.gameObject.SetActive(hasItem);
            itemAmountText.text = $"x{reward.ItemAmount}";
            itemIcon.sprite = hasItem && itemCatalog.TryGet(reward.ItemDefinitionID, out ItemAsset asset) ? asset.icon : null;

            nextHighlight.SetActive(isNext);
        }
        #endregion
    }
}
