using Assets.Source.Core;
using Assets.Source.Service;
using Assets.Source.UI.Component.DailyReward;
using Assets.Source.Utility;
using Contract.DTO.Definition.MetaDomain;
using Contract.DTO.Feature.Game.Response;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Source.UI.Feature.Common
{
    public class DailyRewardView : MonoBehaviour
    {
        #region Attributes
        [Header("Root")]
        [SerializeField] private GameObject canvas;

        [Header("Buttons")]
        [SerializeField] private Button closeButton;
        [SerializeField] private Button claimButton;

        [Header("References")]
        [SerializeField] private Transform content;
        [SerializeField] private DailyRewardItem dailyRewardItemPrefab;

        private UIService uiService;
        private CurrencyService currencyService;

        private readonly List<DailyRewardItem> items = new();
        private bool canClaim;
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
            uiService.OnDailyRewardRequested += Open;
            uiService.OnCloseAllPopupsRequested += Close;
            uiService.OnGlobalInteractableChanged += SetInteractable;

            // Buttons
            closeButton.onClick.AddListener(Close);
            claimButton.onClick.AddListener(Claim);

            canvas.SetActive(false);
        }

        private void OnDestroy()
        {
            // Services
            uiService.OnDailyRewardRequested -= Open;
            uiService.OnCloseAllPopupsRequested -= Close;
            uiService.OnGlobalInteractableChanged -= SetInteractable;

            // Buttons
            closeButton.onClick.RemoveAllListeners();
            claimButton.onClick.RemoveAllListeners();

            ClearItems();
        }

        public void Open()
        {
            canClaim = false;
            canvas.SetActive(true);
            UpdateClaimButton();
            Load(currencyService.FetchDailyReward);
        }

        public void Close()
        {
            canvas.SetActive(false);
            ClearItems();
        }

        private void SetInteractable(
            bool interactable)
        {
            isInteractable = interactable;
            closeButton.interactable = interactable;
            UpdateClaimButton();
        }

        private void UpdateClaimButton()
        {
            claimButton.interactable = isInteractable && canClaim;
        }

        private void Claim()
        {
            Load(currencyService.ClaimDailyReward);
        }

        private void Load(
            Func<Task<DailyRewardStatusDTO>> request)
        {
            AsyncHelper.Run(uiService, async () =>
            {
                var status = await request();

                // Drop the response when the view was closed mid-request
                if (canvas.activeSelf && status != null)
                    Render(status);
            });
        }

        private void Render(
            DailyRewardStatusDTO status)
        {
            ClearItems();

            foreach (DailyRewardDefinitionDTO reward in status.Rewards)
            {
                DailyRewardItem item = Instantiate(dailyRewardItemPrefab, content);
                item.Render(reward, reward.Day == status.NextDay);
                items.Add(item);
            }

            canClaim = !status.ClaimedToday && status.NextDay > 0;
            UpdateClaimButton();
        }

        private void ClearItems()
        {
            foreach (DailyRewardItem item in items)
                if (item != null)
                    Destroy(item.gameObject);

            items.Clear();
        }
        #endregion
    }
}
