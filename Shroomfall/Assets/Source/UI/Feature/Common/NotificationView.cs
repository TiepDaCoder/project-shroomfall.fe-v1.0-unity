using Assets.Source.Core;
using Assets.Source.Service;
using Assets.Source.UI.Component.Notification;
using Assets.Source.UI.Component.QuestProgress;
using Assets.Source.Utility;
using Contract;
using Contract.DTO.Feature.Admin.Command;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Source.UI.Feature.Common
{
    public class NotificationView : MonoBehaviour
    {
        #region Attributes
        [Header("Root")]
        [SerializeField] private GameObject canvas;

        [Header("Buttons")]
        [SerializeField] private Button closeButton;

        [Header("References")]
        [SerializeField] private Transform content;
        [SerializeField] private NotificationItem notificationItemPrefab;

        [Header("New Notification FX")]
        [SerializeField] private MushroomParticle mushroomParticlePrefab;
        [Tooltip("Parent the particles spawn under; put it above the HUD buttons so they draw on top.")]
        [SerializeField] private RectTransform particleRoot;
        [Tooltip("Particles burst from here, e.g. the HUD notification button.")]
        [SerializeField] private RectTransform burstOrigin;
        [SerializeField] private int particleBurstCount = 30;
        [SerializeField] private GameObject unreadIndicator;

        private UIService uiService;
        private NotificationService notificationService;

        // Oldest first; shown newest on top
        private readonly List<NotificationItem> items = new();
        private readonly List<NotificationDTO> pending = new();
        private bool isLoading;
        private int currentLoadId;
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void Awake()
        {
            uiService = ServiceProvider.Get<UIService>();
            notificationService = ServiceProvider.Get<NotificationService>();

            // Services
            uiService.OnNotificationRequested += Open;
            uiService.OnCloseAllPopupsRequested += Close;
            notificationService.OnNotificationReceived += OnNotificationReceived;

            // Buttons
            closeButton.onClick.AddListener(Close);

            canvas.SetActive(false);
            unreadIndicator.SetActive(false);
        }

        private void OnDestroy()
        {
            // Services
            uiService.OnNotificationRequested -= Open;
            uiService.OnCloseAllPopupsRequested -= Close;
            notificationService.OnNotificationReceived -= OnNotificationReceived;

            // Buttons
            closeButton.onClick.RemoveAllListeners();
        }

        public void Open()
        {
            canvas.SetActive(true);
            unreadIndicator.SetActive(false);
            Load();
        }

        public void Close()
        {
            canvas.SetActive(false);
            Clear();

            // Drops any fetch still in flight
            currentLoadId++;
            isLoading = false;
            pending.Clear();
        }

        private void Load()
        {
            Clear();
            pending.Clear();
            isLoading = true;
            int loadId = ++currentLoadId;

            AsyncHelper.Run(uiService, async () =>
            {
                try
                {
                    var history = await notificationService.FetchNotifications();

                    // Closed or reopened while this one was fetching
                    if (loadId != currentLoadId)
                        return;

                    if (history != null)
                        foreach (var notification in history)
                            Add(notification);

                    // Pushed while fetching; Add skips the ones history already had
                    foreach (var notification in pending)
                        Add(notification);
                }
                finally
                {
                    if (loadId == currentLoadId)
                    {
                        isLoading = false;
                        pending.Clear();
                    }
                }
            });
        }

        private void OnNotificationReceived(
            NotificationDTO notification)
        {
            // Skip while the HUD is hidden: particles under an inactive root never run Update, so they would pile up
            if (particleRoot.gameObject.activeInHierarchy)
                MushroomParticle.Burst(mushroomParticlePrefab, particleRoot, burstOrigin.position, particleBurstCount);

            // Closed: mark unread; Open() reloads the history anyway
            if (!canvas.activeSelf)
            {
                unreadIndicator.SetActive(true);
                return;
            }

            if (isLoading)
                pending.Add(notification);
            else
                Add(notification);
        }

        private void Add(
            NotificationDTO notification)
        {
            if (items.Exists(x => x.Id == notification.Id))
                return;

            var item = Instantiate(notificationItemPrefab, content);
            item.Render(notification);
            item.transform.SetAsFirstSibling();
            items.Add(item);

            // Match the server history size
            while (items.Count > Constraint.NOTIFICATION_HISTORY_LIMIT)
            {
                Destroy(items[0].gameObject);
                items.RemoveAt(0);
            }
        }

        private void Clear()
        {
            foreach (var item in items)
                Destroy(item.gameObject);

            items.Clear();
        }
        #endregion
    }
}