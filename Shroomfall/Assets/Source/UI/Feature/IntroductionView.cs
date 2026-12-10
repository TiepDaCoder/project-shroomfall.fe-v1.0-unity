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

        [Header("Frame 2 - Story")]
        [SerializeField] private GameObject[] firstStoryImages;

        [Header("Frame 3 - Story")]
        [SerializeField] private GameObject[] secondStoryImages;

        [Header("Navigation")]
        [SerializeField] private Button continueButton;
        [SerializeField] private Button previousButton;
        [SerializeField] private Button skipButton;

        [Header("Audio")]
        [SerializeField] private AudioClip introductionAppearSound;
        [SerializeField] private AudioClip storyAppearSound;
        [SerializeField] private AudioClip frameChangeSound;

        [Header("Fade Out")]
        [SerializeField] private CanvasGroup fadeCanvasGroup;
        [SerializeField] private float fadeDuration = 1f;

        private static readonly int WipeProgressId = Shader.PropertyToID("_Progress");

        private UIService uiService;
        private AudioService audioService;

        private int currentStoryIndex;
        private int currentFrame;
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
            introductionNextButton.onClick.AddListener(OnIntroductionNextClicked);
            continueButton.onClick.AddListener(OnContinueClicked);
            previousButton.onClick.AddListener(OnPreviousClicked);
            skipButton.onClick.AddListener(OnSkipClicked);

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
            introductionNextButton.onClick.RemoveListener(OnIntroductionNextClicked);
            continueButton.onClick.RemoveListener(OnContinueClicked);
            previousButton.onClick.RemoveListener(OnPreviousClicked);
            skipButton.onClick.RemoveListener(OnSkipClicked);
        }

        private void Initialize()
        {
            currentFrame = 0;
            currentStoryIndex = 0;

            HideAllFrames();

            if (logoRoutine != null)
                StopCoroutine(logoRoutine);
            logoRoutine = StartCoroutine(PlayLogoThenIntroduction());
        }

        // The logo animation plays once to its end, then the introduction frame (and its sound) appears
        private IEnumerator PlayLogoThenIntroduction()
        {
            introductionNextButton.gameObject.SetActive(false);
            continueButton.gameObject.SetActive(false);
            previousButton.gameObject.SetActive(false);
            skipButton.gameObject.SetActive(false);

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
            UpdateButtons();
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
            continueButton.interactable = interactable;
            previousButton.interactable = interactable;
            skipButton.interactable = interactable;
        }

        private void OnIntroductionNextClicked()
        {
            currentFrame = 1;
            currentStoryIndex = 0;
            HideAllFrames();
            audioService.PlayUI(frameChangeSound);
            ShowNextStoryImage(firstStoryImages);
            UpdateButtons();
        }

        private void OnContinueClicked()
        {
            if (currentFrame == 1)
            {
                if (currentStoryIndex < firstStoryImages.Length)
                {
                    ShowNextStoryImage(firstStoryImages);
                    return;
                }

                currentFrame = 2;
                currentStoryIndex = 0;
                HideAllFrames();
                audioService.PlayUI(frameChangeSound);
                ShowNextStoryImage(secondStoryImages);
                UpdateButtons();
                return;
            }

            if (currentFrame == 2)
            {
                if (currentStoryIndex < secondStoryImages.Length)
                {
                    ShowNextStoryImage(secondStoryImages);
                    return;
                }

                FinishIntroduction();
            }
        }

        private void OnPreviousClicked()
        {
            // Previous always goes back to the very beginning.
            currentFrame = 0;
            currentStoryIndex = 0;
            HideAllFrames();
            ShowIntroductionFrame();
            audioService.PlayUI(frameChangeSound);
            UpdateButtons();
        }

        private void OnSkipClicked()
        {
            FinishIntroduction();
        }

        private void ShowIntroductionFrame()
        {
            if (introductionFrame != null)
            {
                introductionFrame.SetActive(true);
                audioService.PlayUI(introductionAppearSound);
            }
        }

        private void ShowNextStoryImage(
            GameObject[] storyImages)
        {
            if (currentStoryIndex >= storyImages.Length)
                return;

            GameObject storyImage = storyImages[currentStoryIndex];
            if (storyImage != null)
            {
                storyImage.SetActive(true);
                audioService.PlayUI(storyAppearSound);
            }

            currentStoryIndex++;

            UpdateButtons();
        }

        private void FinishIntroduction()
        {
            StartCoroutine(FadeOutAndFinish());
        }

        private void UpdateButtons()
        {
            bool isIntroduction = currentFrame == 0;

            // Introduction frame has its own Next button.
            introductionNextButton.gameObject.SetActive(isIntroduction);

            // Hide story navigation buttons during the introduction.
            continueButton.gameObject.SetActive(!isIntroduction);
            previousButton.gameObject.SetActive(!isIntroduction);
            skipButton.gameObject.SetActive(!isIntroduction);
        }

        private void HideAllFrames()
        {
            if (logoFrame != null)
                logoFrame.SetActive(false);

            if (introductionFrame != null)
                introductionFrame.SetActive(false);

            foreach (GameObject storyImage in firstStoryImages)
                if (storyImage != null)
                    storyImage.SetActive(false);

            foreach (GameObject storyImage in secondStoryImages)
                if (storyImage != null)
                    storyImage.SetActive(false);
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