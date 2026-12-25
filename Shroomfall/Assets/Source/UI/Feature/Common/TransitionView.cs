using Assets.Source.Core;
using Assets.Source.Enum;
using Assets.Source.Service;
using System;
using System.Collections;
using System.Linq;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Source.UI.Feature.Common
{
    public class TransitionView : MonoBehaviour
    {
        #region Attributes
        [Header("Dot Wipe")]
        [SerializeField] private CanvasGroup fader;
        [SerializeField] private Image faderImage;
        [SerializeField] private float wipeDuration = 0.6f;

        [Header("Room Toast")]
        [SerializeField] private RectTransform toastPanel;
        [SerializeField] private TMP_Text roomText;
        [SerializeField] private float slideDuration = 0.25f;
        [SerializeField] private float showOffsetY = -150f;
        [SerializeField] private float holdDuration = 3f;

        private UIService uiService;
        private GameService gameService;
        private DefinitionService definitionService;

        private static readonly int ProgressId = Shader.PropertyToID("_Progress");
        private static readonly int ReverseId = Shader.PropertyToID("_Reverse");

        private Material wipeMaterial;
        private Vector2 toastHiddenPosition;
        private Coroutine toastCoroutine;
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void Awake()
        {
            DontDestroyOnLoad(gameObject);

            uiService = ServiceProvider.Get<UIService>();
            gameService = ServiceProvider.Get<GameService>();
            definitionService = ServiceProvider.Get<DefinitionService>();

            // UI Service
            uiService.OnRoomTransitionRequested += OnRoomTransitionRequested;

            // Own instance so animating it never edits a material asset; Progress 0 + not reversed draws nothing
            wipeMaterial = new Material(Shader.Find("Shroomfall/UIDotWipe"));
            faderImage.material = wipeMaterial;
            fader.alpha = 1f;
            fader.blocksRaycasts = false;
            toastHiddenPosition = toastPanel.anchoredPosition;

            // GameScene is only entered from the introduction, which ends fully covered by the same wipe:
            // start covered (reversed at progress 0) so the reveal below continues it seamlessly
            wipeMaterial.SetFloat(ReverseId, 1f);
            wipeMaterial.SetFloat(ProgressId, 0f);
        }

        private IEnumerator Start()
        {
            yield return Wipe(reveal: true);
        }

        private void OnDestroy()
        {
            // UI Service
            uiService.OnRoomTransitionRequested -= OnRoomTransitionRequested;

            Destroy(wipeMaterial);
        }

        private void OnRoomTransitionRequested(
            Func<Task> changeRoom)
        {
            // Ignore spam: a second door or button press while one transition is running
            if (uiService.IsTransitioning)
                return;

            StartCoroutine(Transition(changeRoom));
        }

        private IEnumerator Transition(
            Func<Task> changeRoom)
        {
            uiService.IsTransitioning = true;
            uiService.SetGlobalInteractable(false);
            fader.blocksRaycasts = true;
            HideToastImmediate();

            Task task;

            try
            {
                yield return Wipe(reveal: false);

                try
                {
                    task = changeRoom();
                }
                catch (Exception ex)
                {
                    task = Task.FromException(ex);
                }

                yield return new WaitUntil(() => task.IsCompleted);
                yield return Wipe(reveal: true);
            }
            finally
            {
                // Always give control back, even if the room change failed
                fader.blocksRaycasts = false;
                uiService.SetGlobalInteractable(true);
                uiService.IsTransitioning = false;
            }

            if (task.IsFaulted)
            {
                uiService.ShowToast(ToastType.Error, task.Exception.GetBaseException().Message);
                yield break;
            }

            // Wiped into the intro story: no room to announce yet
            if (!uiService.ShowHUD)
                yield break;

            var room = definitionService.Snapshot?.Rooms?.FirstOrDefault(r => r.Id == gameService.CurrentRoomId);
            roomText.text = definitionService.GetLocalizedText(room?.Presentation?.LocalizedText?.NameKey);
            toastCoroutine = StartCoroutine(PlayRoomToast());
        }

        private IEnumerator PlayRoomToast()
        {
            yield return Slide(toastHiddenPosition + Vector2.up * showOffsetY);
            yield return new WaitForSecondsRealtime(holdDuration);
            yield return Slide(toastHiddenPosition);
            toastCoroutine = null;
        }

        private void HideToastImmediate()
        {
            if (toastCoroutine != null)
            {
                StopCoroutine(toastCoroutine);
                toastCoroutine = null;
            }

            toastPanel.anchoredPosition = toastHiddenPosition;
        }

        // reveal false: dots grow until the screen is black. reveal true: dots shrink away. Both sweep top-left to bottom-right.
        private IEnumerator Wipe(
            bool reveal)
        {
            wipeMaterial.SetFloat(ReverseId, reveal ? 1f : 0f);
            float t = 0f;

            while (t < wipeDuration)
            {
                t += Time.unscaledDeltaTime;
                wipeMaterial.SetFloat(ProgressId, Mathf.Clamp01(t / wipeDuration));
                yield return null;
            }

            wipeMaterial.SetFloat(ProgressId, 1f);
        }

        private IEnumerator Slide(
            Vector2 target)
        {
            Vector2 start = toastPanel.anchoredPosition;
            float t = 0f;

            while (t < slideDuration)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / slideDuration));
                toastPanel.anchoredPosition = Vector2.Lerp(start, target, p);
                yield return null;
            }

            toastPanel.anchoredPosition = target;
        }
        #endregion
    }
}
