using Assets.Source.Core;
using Assets.Source.Service;
using Assets.Source.UI.Component.Chat;
using Assets.Source.Utility;
using Contract;
using Contract.DTO.Feature.Game.Command;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Assets.Source.UI.Feature.Common
{
    public class ChatView : MonoBehaviour
    {
        #region Attributes
        [Header("Canvas")]
        [SerializeField] private GameObject canvas;

        [Header("References")]
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private Transform content;
        [SerializeField] private TMP_Text messagePrefab;
        [SerializeField] private TMP_InputField inputField;

        [Header("Buttons")]
        [SerializeField] private Button closeButton;
        [SerializeField] private Button sendButton;
        [SerializeField] private Button emojiButton;

        [Header("Components")]
        [SerializeField] private EmojiPicker emojiPicker;

        // Any '<' that does not start an emoji tag gets a zero-width space, so TMP shows it as text
        private static readonly Regex unsafeTag = new Regex(@"<(?!sprite=\d+>)");

        private UIService uiService;
        private ChatService chatService;

        private readonly List<(string key, TMP_Text text)> lines = new();
        private readonly List<ChatDTO> pending = new();
        private bool isLoading;
        private int currentLoadId;
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void Awake()
        {
            uiService = ServiceProvider.Get<UIService>();
            chatService = ServiceProvider.Get<ChatService>();

            // Services
            uiService.OnChatRequested += Open;
            uiService.OnCloseAllPopupsRequested += Close;
            chatService.OnMessageReceived += OnMessageReceived;

            // Input
            inputField.characterLimit = Constraint.CHAT_MESSAGE_MAX_LENGTH;
            inputField.onSubmit.AddListener(_ => Send());

            // Buttons
            closeButton.onClick.AddListener(Close);
            sendButton.onClick.AddListener(Send);
            emojiButton.onClick.AddListener(() => emojiPicker.Toggle());

            // Components
            emojiPicker.OnEmojiPicked += InsertEmoji;

            canvas.SetActive(false);
        }

        private void OnDestroy()
        {
            // Services
            uiService.OnChatRequested -= Open;
            uiService.OnCloseAllPopupsRequested -= Close;
            chatService.OnMessageReceived -= OnMessageReceived;

            // Input
            inputField.onSubmit.RemoveAllListeners();

            // Buttons
            closeButton.onClick.RemoveAllListeners();
            sendButton.onClick.RemoveAllListeners();
            emojiButton.onClick.RemoveAllListeners();

            // Components
            emojiPicker.OnEmojiPicked -= InsertEmoji;
        }

        public void Open()
        {
            canvas.SetActive(true);
            emojiPicker.Hide();
            Load();
        }

        public void Close()
        {
            canvas.SetActive(false);
            emojiPicker.Hide();
            Clear();

            // Drops any fetch still in flight
            currentLoadId++;
            isLoading = false;
            pending.Clear();

            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
        }

        private void Load()
        {
            Clear();
            pending.Clear();
            isLoading = true;
            int loadId = ++currentLoadId;

            // No loading overlay: chat history must not block the game
            AsyncHelper.Run(async () =>
            {
                try
                {
                    var history = await chatService.FetchChats();

                    // A newer Load() started while this one was fetching
                    if (loadId != currentLoadId)
                        return;

                    if (history != null)
                        foreach (var chat in history)
                            Append(chat);

                    // Messages that arrived while fetching; Append skips the ones history already had
                    foreach (var chat in pending)
                        Append(chat);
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

        private void OnMessageReceived(
            ChatDTO chat)
        {
            // Closed: Open() reloads the history anyway
            if (!canvas.activeSelf)
                return;

            if (isLoading)
                pending.Add(chat);
            else
                Append(chat);
        }

        private void Append(
            ChatDTO chat)
        {
            string key = $"{chat.PlayerInstanceID}:{chat.CreatedAt.Ticks}";
            if (lines.Exists(x => x.key == key))
                return;

            var text = Instantiate(messagePrefab, content);
            text.text = $"<b>{Sanitize(chat.SenderName)}</b>: {Sanitize(chat.Message)}";
            lines.Add((key, text));

            // Match the server history size
            while (lines.Count > Constraint.CHAT_HISTORY_LIMIT)
            {
                Destroy(lines[0].text.gameObject);
                lines.RemoveAt(0);
            }

            // Rebuild now so the new line has its real height before scrolling
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)content);
            scrollRect.verticalNormalizedPosition = 0f;
        }

        private void Clear()
        {
            foreach (var line in lines)
                Destroy(line.text.gameObject);

            lines.Clear();
        }

        private void Send()
        {
            // Keep the text when it is empty, too long or on cooldown
            if (!chatService.SendChat(inputField.text))
                return;

            inputField.text = string.Empty;
            emojiPicker.Hide();

            // Leave the field so movement keys work again
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
        }

        private void InsertEmoji(
            string tag)
        {
            string current = inputField.text;
            if (current.Length + tag.Length > Constraint.CHAT_MESSAGE_MAX_LENGTH)
                return;

            int position = Mathf.Clamp(inputField.stringPosition, 0, current.Length);
            inputField.text = current.Insert(position, tag);
            inputField.stringPosition = position + tag.Length;
        }

        private static string Sanitize(
            string value)
        {
            return unsafeTag.Replace(value ?? string.Empty, "<");
        }
        #endregion
    }
}