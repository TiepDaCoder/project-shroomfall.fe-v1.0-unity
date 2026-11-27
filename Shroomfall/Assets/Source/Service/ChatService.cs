using Assets.Source.Core;
using Assets.Source.Utility;
using Contract;
using Contract.DTO.Feature.Game.Command;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Assets.Source.Service
{
    public class ChatService : IService
    {
        #region Attributes
        private NetworkService networkService;
        private DateTime lastSentAt = DateTime.MinValue;
        #endregion

        #region Properties
        public bool IsInitialized { get; private set; }

        public event Action<ChatDTO> OnMessageReceived;
        #endregion

        public ChatService() { }

        #region Methods
        public Task InitializeAsync()
        {
            networkService = Core.ServiceProvider.Get<NetworkService>();

            IsInitialized = true;
            return Task.CompletedTask;
        }

        public Task ShutdownAsync()
        {
            return Task.CompletedTask;
        }

        #region Senders
        public async Task<List<ChatDTO>> FetchChats()
        {
            return await HttpCaller.GetAsync<List<ChatDTO>>(
                $"{Configuration.GAME_CONTROLLER}chats");
        }

        // Returns false when the message is not sent, so the caller keeps the text
        public bool SendChat(
            string message)
        {
            message = message?.Trim() ?? string.Empty;
            if (message.Length == 0 || message.Length > Constraint.CHAT_MESSAGE_MAX_LENGTH)
                return false;

            // Same cooldown as the server, because hub errors never reach the client
            var now = DateTime.UtcNow;
            if ((now - lastSentAt).TotalSeconds < Constraint.CHAT_COOLDOWN_SECONDS)
                return false;

            lastSentAt = now;
            _ = networkService.Send(NetworkMethod.Chat, new ChatDTO { Message = message });
            return true;
        }
        #endregion

        #region Receivers
        public void OnMessageChatted(
            ChatDTO dto)
        {
            CoroutineRunner.Instance.Schedule(() =>
            {
                if (dto != null)
                    OnMessageReceived?.Invoke(dto);
            });
        }
        #endregion
        #endregion
    }
}