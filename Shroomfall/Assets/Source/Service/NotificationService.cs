using Assets.Source.Core;
using Assets.Source.Utility;
using Contract.DTO.Feature.Admin.Command;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Assets.Source.Service
{
    public class NotificationService : IService
    {
        #region Attributes
        #endregion

        #region Properties
        public bool IsInitialized { get; private set; }

        public event Action<NotificationDTO> OnNotificationReceived;
        #endregion

        public NotificationService() { }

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
        // Oldest first
        public async Task<List<NotificationDTO>> FetchNotifications()
        {
            return await HttpCaller.GetAsync<List<NotificationDTO>>(
                $"{Configuration.GAME_CONTROLLER}notifications");
        }
        #endregion

        #region Receivers
        public void OnNotificationPushed(
            NotificationDTO dto)
        {
            CoroutineRunner.Instance.Schedule(() =>
            {
                if (dto != null)
                    OnNotificationReceived?.Invoke(dto);
            });
        }
        #endregion
        #endregion
    }
}