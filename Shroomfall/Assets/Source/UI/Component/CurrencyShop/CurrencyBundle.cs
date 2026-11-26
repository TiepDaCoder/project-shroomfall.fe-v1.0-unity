using Assets.Source.UI.Component.Quest;
using Contract.DTO.Definition.MetaDomain;
using Contract.Enum.MetaDomain.Currency;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Source.UI.Component.CurrencyShop
{
    public class CurrencyBundle : MonoBehaviour
    {
        #region Attributes
        [Header("References")]
        [SerializeField] private Image bundleImage;
        [SerializeField] private TMP_Text priceText;
        [SerializeField] private TMP_Text remainingTimeText;
        [SerializeField] private TMP_Text amountText;

        [Header("Buttons")]
        [SerializeField] private UnityEngine.UI.Button buyButton;

        [Header("Type Images")]
        [SerializeField] private Sprite smallImage;
        [SerializeField] private Sprite mediumImage;
        [SerializeField] private Sprite largeImage;
        [SerializeField] private Sprite hugeImage;

        private CurrencyBundleDefinitionDTO bundle;
        private DateTime expiredAtUtc;
        private Action onBuy;
        private bool isInteractable = true;
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void Awake()
        {
            // Buttons
            buyButton.onClick.AddListener(OnBuy);
        }

        private void OnDestroy()
        {
            // Buttons
            buyButton.onClick.RemoveAllListeners();
        }

        private void Update()
        {
            if (bundle != null)
                RenderRemainingTime();
        }

        public void Render(
            CurrencyBundleDefinitionDTO bundle,
            Action onBuy)
        {
            this.bundle = bundle;
            this.onBuy = onBuy;

            expiredAtUtc = QuestItem.ToUtc(bundle.ExpiredAt);

            bundleImage.sprite = bundle.Type switch
            {
                CurrencyBundleType.Small => smallImage,
                CurrencyBundleType.Medium => mediumImage,
                CurrencyBundleType.Large => largeImage,
                CurrencyBundleType.Huge => hugeImage,
                _ => null
            };

            priceText.text = $"{bundle.Price:N0} VND";
            amountText.text = $"{bundle.Amount:N0}";

            RenderRemainingTime();
        }

        public void SetInteractable(
            bool interactable)
        {
            isInteractable = interactable;
            RenderRemainingTime();
        }

        private void RenderRemainingTime()
        {
            TimeSpan remaining = expiredAtUtc - DateTime.UtcNow;
            if (remaining < TimeSpan.Zero)
                remaining = TimeSpan.Zero;

            remainingTimeText.text = remaining.TotalDays >= 1
                ? $"{(int)remaining.TotalDays}d {remaining:hh\\:mm\\:ss}"
                : remaining.ToString(@"hh\:mm\:ss");

            // Server rejects expired bundles, so don't let the player try
            buyButton.interactable = isInteractable && remaining > TimeSpan.Zero;
        }

        private void OnBuy()
        {
            onBuy?.Invoke();
        }
        #endregion
    }
}