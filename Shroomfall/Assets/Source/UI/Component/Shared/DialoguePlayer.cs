using Assets.Source.Core;
using Assets.Source.Data;
using Assets.Source.Service;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Assets.Source.UI.Component.Shared
{
    public abstract class DialoguePlayer : MonoBehaviour
    {
        #region Attributes
        [Header("Root")]
        [SerializeField] protected GameObject canvas;

        [Header("Page")]
        [SerializeField] private Image image;
        [SerializeField] private Image speakerImage;
        [SerializeField] private TMP_Text speakerNameText;
        [SerializeField] private TMP_Text lineText;
        [SerializeField] private GameObject continueHint;

        [Header("Typing")]
        [SerializeField] private float charactersPerSecond = 40f;

        protected UIService uiService;
        private LocalizeService localizeService;

        private DialogueSO dialogue;
        private int pageIndex;
        private int lineIndex;
        private float visibleCharacters;
        private Action onFinished;
        private int openedFrame;
        #endregion

        #region Properties
        protected bool IsPlaying => dialogue != null;
        private bool IsLineComplete => lineText.maxVisibleCharacters >= lineText.textInfo.characterCount;
        #endregion

        #region Methods
        protected virtual void Awake()
        {
            uiService = ServiceProvider.Get<UIService>();
            localizeService = ServiceProvider.Get<LocalizeService>();

            // Localize Service
            localizeService.OnLocaleChanged += ShowLine;

            canvas.SetActive(false);
        }

        protected virtual void OnDestroy()
        {
            // Localize Service
            localizeService.OnLocaleChanged -= ShowLine;
        }

        private void Update()
        {
            // Wait for the wipe to finish, so no line is typed or skipped behind it
            if (dialogue == null || uiService.IsTransitioning)
                return;

            if (!IsLineComplete)
            {
                visibleCharacters += charactersPerSecond * Time.unscaledDeltaTime;
                lineText.maxVisibleCharacters = (int)visibleCharacters;
            }

            continueHint.SetActive(IsLineComplete);

            // The Space press that opened the box (talking to an NPC) must not also skip its first line
            if (Time.frameCount == openedFrame)
                return;

            bool pressed = (Keyboard.current?.spaceKey.wasPressedThisFrame ?? false)
                || (Keyboard.current?.enterKey.wasPressedThisFrame ?? false)
                || (Mouse.current?.leftButton.wasPressedThisFrame ?? false);
            if (!pressed)
                return;

            if (!IsLineComplete)
                lineText.maxVisibleCharacters = lineText.textInfo.characterCount;
            else
                Advance();
        }

        protected void Play(
            DialogueSO dialogue,
            Action onFinished)
        {
            this.dialogue = dialogue;
            this.onFinished = onFinished;
            pageIndex = 0;
            lineIndex = 0;
            openedFrame = Time.frameCount;

            canvas.SetActive(true);
            continueHint.SetActive(false);
            ShowLine();
        }

        protected void Stop()
        {
            dialogue = null;
            onFinished = null;
        }

        private void Advance()
        {
            var page = dialogue.pages[pageIndex];
            if (++lineIndex >= page.lineKeys.Length)
            {
                lineIndex = 0;
                pageIndex++;
            }

            if (pageIndex < dialogue.pages.Length)
            {
                ShowLine();
                return;
            }

            if (dialogue.next != null)
            {
                dialogue = dialogue.next;
                pageIndex = 0;
                ShowLine();
                return;
            }

            // Stays on screen until the caller closes it, so nothing behind it flashes before a transition covers it
            var finished = onFinished;
            dialogue = null;
            onFinished = null;
            finished?.Invoke();
        }

        private void ShowLine()
        {
            if (dialogue == null)
                return;

            var page = dialogue.pages[pageIndex];
            image.sprite = page.image;
            image.enabled = page.image != null;

            if (speakerImage != null)
            {
                speakerImage.sprite = dialogue.speakerSprite;
                speakerImage.enabled = dialogue.speakerSprite != null;
            }

            if (speakerNameText != null)
                speakerNameText.text = string.IsNullOrEmpty(dialogue.speakerNameKey) ? string.Empty : localizeService.Get(dialogue.speakerNameKey);

            lineText.text = localizeService.Get(page.lineKeys[lineIndex]);
            lineText.ForceMeshUpdate();
            visibleCharacters = 0f;
            lineText.maxVisibleCharacters = 0;
        }
        #endregion
    }
}
