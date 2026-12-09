using Assets.Source.Core;
using Assets.Source.Service;

namespace Assets.Source.Utility
{
    public static class MessageTable
    {
        // Backend's default code for unhandled errors; shown when a code has no translation
        private const string UNEXPECTED_ERROR_KEY = "api.global-exception-handler.claim-missing-user-id";

        #region Methods
        public static string Get(
            string key)
        {
            var localizeService = ServiceProvider.Get<LocalizeService>();
            if (localizeService == null)
                return key;

            var value = localizeService.Get(key);
            return value != key ? value : localizeService.Get(UNEXPECTED_ERROR_KEY);
        }
        #endregion
    }
}