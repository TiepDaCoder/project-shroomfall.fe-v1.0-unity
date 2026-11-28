using Assets.Source.Core;
using Assets.Source.Data;
using Assets.Source.Service;
using Contract.DTO.Feature.Admin.Command;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Source.UI.Component.Notification
{
    public class NotificationItem : MonoBehaviour
    {
        #region Attributes
        [Header("References")]
        [SerializeField] private TMP_Text objectiveText;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private Image typeIcon;

        [Header("Data")]
        [SerializeField] private NotificationTypeCatalogSO typeCatalog;

        private LocalizeService localizeService;
        private NotificationDTO notification;
        #endregion

        #region Properties
        public string Id { get; private set; }
        #endregion

        #region Methods
        private void Awake()
        {
            localizeService = ServiceProvider.Get<LocalizeService>();
            localizeService.OnLocaleChanged += RenderTexts;
        }

        private void OnDestroy()
        {
            localizeService.OnLocaleChanged -= RenderTexts;
        }

        public void Render(
            NotificationDTO notification)
        {
            this.notification = notification;
            Id = notification.Id;

            RenderTexts();

            var icon = typeCatalog.Get(notification.Type);
            typeIcon.sprite = icon;
            typeIcon.enabled = icon != null;
        }

        private void RenderTexts()
        {
            if (notification == null)
                return;

            objectiveText.text = GetText(notification.Objective);
            messageText.text = GetText(notification.Message);
        }

        private string GetText(
            LocaleNotificationDTO locale)
        {
            var entries = locale?.Entries;
            return entries?.FirstOrDefault(e => e.Key == localizeService.CurrentLocale)?.Value
                ?? entries?.FirstOrDefault()?.Value
                ?? string.Empty;
        }
        #endregion
    }
}