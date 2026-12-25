using Assets.Source.Core;
using Assets.Source.Data;
using Assets.Source.Service;
using Assets.Source.UI.Component.Shared;
using Assets.Source.UI.Model;
using Contract.Enum.EntityDomain;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;

namespace Assets.Source.UI.Component.Session
{
    public class SessionEntry : MonoBehaviour
    {
        #region Attributes
        [Header("Preview")]
        [SerializeField] private EntityPreviewView entityPreviewView;

        [Header("Texts")]
        [SerializeField] private TMP_Text playerNameText;
        [SerializeField] private TMP_Text classText;
        [SerializeField] private TMP_Text createdText;
        [SerializeField] private TMP_Text savedText;

        [Header("Badges")]
        [SerializeField] private GameObject newBadge;

        [Header("Buttons")]
        [SerializeField] private UnityEngine.UI.Button loadButton;

        [Header("Tutorial")]
        [SerializeField] private DialogueSO farewellDialogue;

        private UIService uiService;
        private SessionService sessionService;
        private TutorialService tutorialService;

        private string sessionId;
        private TutorialStep tutorialStep;
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void Awake()
        {
            uiService = ServiceProvider.Get<UIService>();
            sessionService = ServiceProvider.Get<SessionService>();
            tutorialService = ServiceProvider.Get<TutorialService>();

            // Buttons
            loadButton.onClick.AddListener(OnLoadClicked);
        }

        private void OnLoadClicked()
        {
            if (string.IsNullOrEmpty(sessionId))
                return;

            string id = sessionId;

            // First adventure: wipe into the story, then the world loads behind a second wipe.
            // The family's farewell ends the Story step, so the first quest only shows after it
            if (tutorialStep == TutorialStep.Story)
            {
                uiService.TransitionRoom(() =>
                {
                    uiService.PlayIntroStory(async () =>
                    {
                        await sessionService.LoadSession(id);
                        uiService.PlayDialogue(farewellDialogue, () => tutorialService.CompleteStep(TutorialStep.Story));
                    });
                    return Task.CompletedTask;
                });
                return;
            }

            uiService.TransitionRoom(() => sessionService.LoadSession(id));
        }

        public void Bind(
            SessionEntryModel model)
        {
            sessionId = model.SessionId;
            tutorialStep = model.TutorialStep;
            SetText(playerNameText, model.PlayerName);
            SetText(classText, model.ClassName);
            SetText(createdText, model.CreatedText);
            SetText(savedText, model.SavedText);
            if (newBadge != null)
                newBadge.SetActive(model.IsNew);
            entityPreviewView.Apply(model.Entity, model.SkinColor, EntityDirection.DOWN, model.Layers);
        }

        public void SetInteractable(
            bool interactable)
        {
            loadButton.interactable = interactable;
        }

        private static void SetText(
            TMP_Text text,
            string value)
        {
            if (text != null)
                text.text = value ?? string.Empty;
        }
        #endregion
    }
}