using Assets.Source.Utility;
using Contract.DTO.Definition.MetaDomain;
using Contract.DTO.Feature.Game.Response;
using Contract.DTO.Feature.Payment.Response;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Assets.Source.Service
{
    public class CurrencyService : IService
    {
        #region Attributes
        #endregion

        #region Properties
        public bool IsInitialized { get; private set; }
        #endregion

        public CurrencyService() { }

        #region Methods
        public Task InitializeAsync()
        {
            IsInitialized = true;
            return Task.CompletedTask;
        }

        public Task ShutdownAsync()
        {
            return Task.CompletedTask;
        }

        #region Senders
        public async Task<List<CurrencyBundleDefinitionDTO>> FetchActiveCurrencyBundles()
        {
            return await HttpCaller.GetAsync<List<CurrencyBundleDefinitionDTO>>(
                $"{Configuration.PAYMENT_CONTROLLER}currency-bundles");
        }

        public async Task<CurrencyBundlePaymentDTO> BuyCurrencyBundle(
            string currencyBundleId)
        {
            // Endpoint takes the id from the route only; the body is ignored
            return await HttpCaller.PostAsync<object, CurrencyBundlePaymentDTO>(
                $"{Configuration.PAYMENT_CONTROLLER}currency-bundle/{Uri.EscapeDataString(currencyBundleId)}/buy", null);
        }

        public async Task<DailyRewardStatusDTO> FetchDailyReward()
        {
            return await HttpCaller.GetAsync<DailyRewardStatusDTO>(
                $"{Configuration.GAME_CONTROLLER}daily-reward");
        }

        // The new balance arrives through the economic update, not in this response
        public async Task<DailyRewardStatusDTO> ClaimDailyReward()
        {
            return await HttpCaller.PostAsync<object, DailyRewardStatusDTO>(
                $"{Configuration.GAME_CONTROLLER}daily-reward/claim", null);
        }
        #endregion

        #region Receivers
        #endregion
        #endregion
    }
}