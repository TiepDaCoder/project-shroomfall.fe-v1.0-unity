using Assets.Source.Core;
using Assets.Source.Service;
using Assets.Source.UI.Component.CurrencyShop;
using Assets.Source.Utility;
using Contract.DTO.Definition.MetaDomain;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Source.UI.Feature.Common
{
    public class CurrencyShopView : MonoBehaviour
    {
        #region Attributes
        [Header("Root")]
        [SerializeField] private GameObject canvas;

        [Header("Buttons")]
        [SerializeField] private Button closeButton;

        [Header("References")]
        [SerializeField] private Transform content;
        [SerializeField] private CurrencyBundle currencyBundlePrefab;

        private UIService uiService;
        private CurrencyService currencyService;

        private readonly List<CurrencyBundle> currencyBundles = new();
        private bool isInteractable = true;
        #endregion

        #region Properties
        #endregion

        #region Methods
        public void Awake()
        {
            uiService = ServiceProvider.Get<UIService>();
            currencyService = ServiceProvider.Get<CurrencyService>();

            // Services
            uiService.OnCurrencyShopRequested += Open;
            uiService.OnCloseAllPopupsRequested += Close;
            uiService.OnGlobalInteractableChanged += SetInteractable;

            // Buttons
            closeButton.onClick.AddListener(Close);

            canvas.SetActive(false);
        }

        private void OnDestroy()
        {
            // Services
            uiService.OnCurrencyShopRequested -= Open;
            uiService.OnCloseAllPopupsRequested -= Close;
            uiService.OnGlobalInteractableChanged -= SetInteractable;

            // Buttons
            closeButton.onClick.RemoveAllListeners();

            ClearCurrencyBundles();
        }

        public void Open()
        {
            canvas.SetActive(true);
            Fetch();
        }

        public void Close()
        {
            canvas.SetActive(false);
            ClearCurrencyBundles();
        }

        private void SetInteractable(
            bool interactable)
        {
            isInteractable = interactable;
            closeButton.interactable = interactable;

            foreach (CurrencyBundle bundle in currencyBundles)
                bundle.SetInteractable(interactable);
        }

        #region Currency Bundles
        private void Fetch()
        {
            AsyncHelper.Run(uiService, async () =>
            {
                var result = await currencyService.FetchActiveCurrencyBundles();

                // Drop the response when the shop was closed mid-request
                if (!canvas.activeSelf)
                    return;

                Render(result);
            });
        }

        private void Render(
            List<CurrencyBundleDefinitionDTO> bundles)
        {
            ClearCurrencyBundles();

            if (bundles == null)
                return;

            foreach (CurrencyBundleDefinitionDTO bundle in bundles)
            {
                string bundleId = bundle.Id;
                CurrencyBundle currencyBundle = Instantiate(currencyBundlePrefab, content);
                currencyBundle.Render(bundle, () => Buy(bundleId));
                currencyBundle.SetInteractable(isInteractable);
                currencyBundles.Add(currencyBundle);
            }
        }

        private void Buy(
            string currencyBundleId)
        {
            AsyncHelper.Run(uiService, async () =>
            {
                var payment = await currencyService.BuyCurrencyBundle(currencyBundleId);

                // Player pays on the payOS checkout page; the webhook credits the money afterwards
                if (!string.IsNullOrWhiteSpace(payment?.CheckoutUrl))
                    Application.OpenURL(payment.CheckoutUrl);
            });
        }

        private void ClearCurrencyBundles()
        {
            foreach (CurrencyBundle bundle in currencyBundles)
            {
                if (bundle != null)
                    Destroy(bundle.gameObject);
            }

            currencyBundles.Clear();
        }
        #endregion
        #endregion
    }
}