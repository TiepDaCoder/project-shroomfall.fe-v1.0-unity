using Assets.Source.Core;
using Assets.Source.Enum;
using Assets.Source.Service;
using Assets.Source.Utility;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Assets.Source.UI.Feature
{
    public class IntroductionView : MonoBehaviour
    {
        #region Attributes
        [Header("Canvas")]
        [SerializeField] private GameObject canvas;

        [Header("Frame 0 - Logo")]
        [SerializeField] private GameObject logoFrame;
        [SerializeField] private Animator logoAnimator;
        [SerializeField] private AudioClip logoSound;
        [SerializeField] private AudioClip logoExitSound;
        [SerializeField] private float logoShrinkDuration = 0.5f;

        [Header("Frame 1 - Introduction")]
        [SerializeField] private GameObject introductionFrame;
        [SerializeField] private Button introductionNextButton;
        [SerializeField] private AudioClip avatarSound;

        [Header("Fade Out")]
        [SerializeField] private CanvasGroup fadeCanvasGroup;
        [SerializeField] private float fadeDuration = 1f;

        private static readonly int WipeProgressId = Shader.PropertyToID("_Progress");

        private UIService uiService;
        private AudioService audioService;

        private Coroutine logoRoutine;
        private Material wipeMaterial;
        private Vector3 logoStartScale;
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void Awake()
        {
            uiService = ServiceProvider.Get<UIService>();
            audioService = ServiceProvider.Get<AudioService>();

            if (logoFrame != null)
                logoStartScale = logoFrame.transform.localScale;

            // UI Service
            uiService.OnUIStateChanged += OnUIStateChanged;
            uiService.OnGlobalInteractableChanged += SetInteractable;

            // Buttons
            introductionNextButton.onClick.AddListener(FinishIntroduction);

            Initialize();
        }

        private void OnDestroy()
        {
            if (wipeMaterial != null)
                Destroy(wipeMaterial);

            // UI Service
            uiService.OnUIStateChanged -= OnUIStateChanged;
            uiService.OnGlobalInteractableChanged -= SetInteractable;

            // Buttons
            introductionNextButton.onClick.RemoveListener(FinishIntroduction);
        }

        private void Initialize()
        {
            HideAllFrames();

            if (logoRoutine != null)
                StopCoroutine(logoRoutine);
            logoRoutine = StartCoroutine(PlayLogoThenIntroduction());
        }

        private IEnumerator PlayLogoThenIntroduction()
        {
            introductionNextButton.gameObject.SetActive(false);

            if (logoFrame != null && logoAnimator != null)
            {
                // Back to full size in case a previous run was cut off mid-shrink
                logoFrame.transform.localScale = logoStartScale;
                logoFrame.SetActive(true);
                audioService.PlayUI(logoSound);

                yield return null;

                while (logoAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f)
                    yield return null;

                yield return ShrinkLogoOut();
                logoFrame.SetActive(false);
            }

            logoRoutine = null;
            ShowIntroductionFrame();
            introductionNextButton.gameObject.SetActive(true);
        }

        private IEnumerator ShrinkLogoOut()
        {
            Transform logo = logoFrame.transform;
            Vector3 start = logo.localScale;
            float elapsed = 0f;

            audioService.PlayUI(logoExitSound);

            while (elapsed < logoShrinkDuration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / logoShrinkDuration);
                logo.localScale = Vector3.Lerp(start, Vector3.zero, progress * progress);
                yield return null;
            }

            logo.localScale = Vector3.zero;
        }

        private void OnUIStateChanged(
            UIService service)
        {
            bool visible = service.ShowIntroduction;
            canvas.SetActive(visible);

            if (visible)
                Initialize();
        }

        private void SetInteractable(
            bool interactable)
        {
            introductionNextButton.interactable = interactable;
        }

        private void ShowIntroductionFrame()
        {
            if (introductionFrame != null)
            {
                introductionFrame.SetActive(true);
                audioService.PlayUI(avatarSound);
            }
        }

        private void FinishIntroduction()
        {
            StartCoroutine(FadeOutAndFinish());
        }

        private void HideAllFrames()
        {
            if (logoFrame != null)
                logoFrame.SetActive(false);

            if (introductionFrame != null)
                introductionFrame.SetActive(false);
        }

        private IEnumerator FadeOutAndFinish()
        {
            // Prevent further interaction during the fade.
            SetInteractable(false);
            fadeCanvasGroup.blocksRaycasts = true;

            // Same dot wipe as room transitions: dots grow until the screen is black.
            // GameScene's TransitionView starts covered and shrinks the dots away.
            wipeMaterial = new Material(Shader.Find("Shroomfall/UIDotWipe"));
            wipeMaterial.SetFloat(WipeProgressId, 0f);
            fadeCanvasGroup.GetComponent<Image>().material = wipeMaterial;
            fadeCanvasGroup.alpha = 1f;
            float elapsed = 0f;

            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;
                wipeMaterial.SetFloat(WipeProgressId, Mathf.Clamp01(elapsed / fadeDuration));
                yield return null;
            }

            wipeMaterial.SetFloat(WipeProgressId, 1f);
            HideAllFrames();

            // Change to main menu
            audioService.PlayMusic();
            SceneManager.LoadScene($"{Configuration.GAME_SCENE}");
            uiService.SetState(UIState.MainMenu);
        }
        #endregion
    }
}