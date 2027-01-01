using Assets.Source.Core;
using Assets.Source.Data;
using Assets.Source.Enum;
using Contract.Enum.MetaDomain.Item;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Assets.Source.Service
{
    public class UIService : IService
    {
        #region Attributes
        #endregion

        #region Properties
        public bool IsInitialized { get; private set; } = false;
        public bool ShowMainMenu { get; private set; }
        public bool ShowCreateCharacter { get; private set; }
        public bool ShowListCharacter { get; private set; }
        public bool ShowSignIn { get; private set; }
        public bool ShowSignUp { get; private set; }
        public bool ShowHUD { get; private set; }
        public bool ShowInGame { get; private set; }
        public bool ShowIntroduction { get; private set; }
        public bool ShowStory { get; private set; }
        public UIState State { get; private set; }
        public CursorType CurrentCursor { get; private set; }
        public bool IsBackpackOpen { get; private set; }
        public bool IsMapOpen { get; private set; }
        public HashSet<string> MapRoomIds { get; } = new();
        public bool IsReportCapturing { get; set; }
        public bool IsTransitioning { get; set; }
        public bool IsDialogueOpen { get; set; }

        public event Action<UIService> OnUIStateChanged;
        public event Action OnBackpackToggle;
        public event Action OnMapToggle;
        public event Action<(ToastType type, string message)> OnToastRequested;
        public event Action<bool> OnLoadingRequested;
        public event Action<Func<Task>> OnRoomTransitionRequested;
        public event Action<Func<Task>> OnIntroStoryRequested;
        public event Action<DialogueSO, Func<Task>, bool> OnDialogueRequested;
        public event Action OnSettingRequested;
        public event Action OnTravelBoardRequested;
        public event Action OnShopRequested;
        public event Action<CraftType> OnCraftingRequested;
        public event Action OnStorageRequested;
        public event Action OnQuestRequested;
        public event Action OnReportRequested;
        public event Action OnCurrencyShopRequested;
        public event Action OnDailyRewardRequested;
        public event Action OnChatRequested;
        public event Action OnNotificationRequested;
        public event Action<string> OnBannedRequested;
        public event Action OnGalleryRequested;
        public event Action OnCloseAllPopupsRequested;
        public event Action<bool> OnGlobalInteractableChanged;
        public event Action<CursorType> OnCursorChanged;
        public event Action<(string message, Vector2 screenPosition)> OnCursorMessageRequested;

        private LocalizeService localizeService;
        #endregion

        public UIService() { }

        #region Methods
        public Task InitializeAsync()
        {
            localizeService = ServiceProvider.Get<LocalizeService>();

            IsInitialized = true;
            return Task.CompletedTask;
        }

        public Task ShutdownAsync()
        {
            return Task.CompletedTask;
        }

        public void SetState(
            UIState state)
        {
            if (State == state)
                return;

            if (State == UIState.HUD)
            {
                CloseAllPopups();

                // The HUD always comes back with the backpack closed
                if (IsBackpackOpen)
                    ToggleBackpack();
            }

            ShowMainMenu = state == UIState.MainMenu;
            ShowCreateCharacter = state == UIState.CreateCharacter;
            ShowListCharacter = state == UIState.ListCharacter;
            ShowSignIn = state == UIState.SignIn;
            ShowSignUp = state == UIState.SignUp;
            ShowHUD = state == UIState.HUD;
            ShowIntroduction = state == UIState.Introduction;
            ShowStory = state == UIState.Story;

            State = state;
            OnUIStateChanged?.Invoke(this);
        }

        public void ToggleBackpack()
        {
            IsBackpackOpen = !IsBackpackOpen;
            OnBackpackToggle?.Invoke();
        }

        public void ToggleMap()
        {
            IsMapOpen = !IsMapOpen;
            OnMapToggle?.Invoke();
        }

        public void ShowToast(
            ToastType type,
            string message)
        {
            OnToastRequested?.Invoke((type, message));
        }

        public void ShowLoading(
            bool isShown)
        {
            OnLoadingRequested?.Invoke(isShown);
        }

        public void TransitionRoom(
            Func<Task> changeRoom)
        {
            OnRoomTransitionRequested?.Invoke(changeRoom);
        }

        public void PlayIntroStory(
            Func<Task> afterStory)
        {
            SetState(UIState.Story);
            OnIntroStoryRequested?.Invoke(afterStory);
        }

        public void PlayDialogue(
            DialogueSO dialogue,
            Func<Task> afterDialogue = null,
            bool fadeOut = false)
        {
            OnDialogueRequested?.Invoke(dialogue, afterDialogue, fadeOut);
        }

        public void ShowSetting()
        {
            OnSettingRequested?.Invoke();
        }

        public void ShowTravelBoard()
        {
            OnTravelBoardRequested?.Invoke();
        }

        public void ShowShop()
        {
            OnShopRequested?.Invoke();
        }

        public void ShowCrafting(
            CraftType type)
        {
            OnCraftingRequested?.Invoke(type);
        }

        public void ShowStorage()
        {
            OnStorageRequested?.Invoke();
        }

        public void ShowQuest()
        {
            OnQuestRequested?.Invoke();
        }

        public void ShowReport()
        {
            OnReportRequested?.Invoke();
        }

        public void ShowCurrencyShop()
        {
            OnCurrencyShopRequested?.Invoke();
        }

        public void ShowDailyReward()
        {
            OnDailyRewardRequested?.Invoke();
        }

        public void ShowChat()
        {
            OnChatRequested?.Invoke();
        }

        public void ShowNotification()
        {
            OnNotificationRequested?.Invoke();
        }

        public void ShowBanned(
            string reason = null)
        {
            OnBannedRequested?.Invoke(reason);
        }

        public void ShowGallery()
        {
            OnGalleryRequested?.Invoke();
        }

        public void CloseAllPopups()
        {
            OnCloseAllPopupsRequested?.Invoke();
        }

        public bool IsPointerOverControl(
            Vector2 screenPosition)
        {
            if (EventSystem.current == null)
                return false;

            var results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = screenPosition }, results);

            foreach (RaycastResult result in results)
            {
                if (result.gameObject.GetComponentInParent<Selectable>() != null)
                    return true;
            }

            return false;
        }

        public void SetGlobalInteractable(
            bool interactable)
        {
            OnGlobalInteractableChanged?.Invoke(interactable);
        }

        public void SetCursor(
            CursorType type)
        {
            if (CurrentCursor == type)
                return;

            CurrentCursor = type;
            OnCursorChanged?.Invoke(type);
        }

        public void ShowCursorMessage(
            string localizeKey,
            Vector2 screenPosition)
        {
            var message = localizeService.Get(localizeKey);
            if (string.IsNullOrEmpty(message))
                return;

            OnCursorMessageRequested?.Invoke((message, screenPosition));
        }

        #region Senders
        #endregion

        #region Receivers
        #endregion
        #endregion
    }
}