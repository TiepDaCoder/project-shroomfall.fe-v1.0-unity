using Assets.Source.Core;
using Assets.Source.Service;
using Assets.Source.UI.Model;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace Assets.Source.UI.Feature.HUD
{
    public class BeginnerQuestView : MonoBehaviour
    {
        #region Attributes
        [Header("References")]
        [SerializeField] private RectTransform box;
        [SerializeField] private BeginnerQuestModel[] quests;

        [Header("Slide")]
        [SerializeField] private float slideDistance = 0f;
        [SerializeField] private float slideDuration = 0.35f;

        private TutorialService tutorialService;

        private Vector2 shownPosition;
        private Vector2 hiddenPosition;
        private GameObject shownRoot;
        private Coroutine slideCoroutine;
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void Awake()
        {
            tutorialService = ServiceProvider.Get<TutorialService>();

            // Shown position is wherever the box is placed in the editor
            shownPosition = box.anchoredPosition;
            float distance = slideDistance > 0f ? slideDistance : box.rect.width;
            hiddenPosition = shownPosition + new Vector2(distance, 0f);
            box.anchoredPosition = hiddenPosition;
            ShowRoot();

            // Services
            tutorialService.OnStepChanged += Refresh;

            Refresh();
        }

        private void OnDestroy()
        {
            // Services
            tutorialService.OnStepChanged -= Refresh;
        }

        private void OnEnable()
        {
            if (tutorialService != null)
                Refresh();
        }

        private void OnDisable()
        {
            if (slideCoroutine == null)
                return;

            slideCoroutine = null;
            ShowRoot();
            box.anchoredPosition = shownRoot == null ? hiddenPosition : shownPosition;
        }

        private void Refresh()
        {
            // A step without its own root has no quest box
            GameObject root = quests.FirstOrDefault(quest => quest.Step == tutorialService.Step)?.Root;
            if (root == shownRoot)
                return;

            shownRoot = root;
            if (!isActiveAndEnabled)
            {
                ShowRoot();
                box.anchoredPosition = root == null ? hiddenPosition : shownPosition;
                return;
            }

            if (slideCoroutine != null)
                StopCoroutine(slideCoroutine);

            slideCoroutine = StartCoroutine(Swap());
        }

        private IEnumerator Swap()
        {
            if (box.anchoredPosition != hiddenPosition)
                yield return Slide(hiddenPosition);

            ShowRoot();

            if (shownRoot != null)
                yield return Slide(shownPosition);

            slideCoroutine = null;
        }

        private void ShowRoot()
        {
            foreach (BeginnerQuestModel quest in quests)
            {
                if (quest.Root != null)
                    quest.Root.SetActive(false);
            }

            if (shownRoot != null)
                shownRoot.SetActive(true);
        }

        private IEnumerator Slide(
            Vector2 target)
        {
            Vector2 start = box.anchoredPosition;
            float elapsed = 0f;

            while (elapsed < slideDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / slideDuration);
                float easedT = 1f - Mathf.Pow(1f - t, 3f);
                box.anchoredPosition = Vector2.Lerp(start, target, easedT);
                yield return null;
            }

            box.anchoredPosition = target;
        }
        #endregion
    }
}
