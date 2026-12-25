using Assets.Source.Core;
using Assets.Source.Data;
using Assets.Source.Enum;
using Assets.Source.Service;
using Contract.Enum.EntityDomain;
using UnityEngine;

namespace Assets.Source.Gameplay.Component.Input
{
    public class TriggerView : MonoBehaviour
    {
        #region Attributes
        [SerializeField] private TriggerPlateType type;
        [SerializeField] private string hubRoomSpatialId;
        [Tooltip("Only used by the Dialogue type")]
        [SerializeField] private DialogueSO dialogue;

        [Header("Tutorial Old Man")]
        [SerializeField] private DialogueSO meetDialogue;
        [SerializeField] private DialogueSO notYetDialogue;
        [SerializeField] private DialogueSO thanksDialogue;

        private SessionService sessionService;
        private UIService uiService;
        private TutorialService tutorialService;
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void Awake()
        {
            sessionService = ServiceProvider.Get<SessionService>();
            uiService = ServiceProvider.Get<UIService>();
            tutorialService = ServiceProvider.Get<TutorialService>();
        }

        public void Interact()
        {
            switch (type)
            {
                case TriggerPlateType.BackHome:
                    uiService.TransitionRoom(() => sessionService.BackHomeAsync());
                    break;

                case TriggerPlateType.EnterHub:
                    uiService.TransitionRoom(() => sessionService.EnterHubAsync(hubRoomSpatialId));
                    break;

                case TriggerPlateType.TravelBoard:
                    uiService.ShowTravelBoard();
                    break;

                case TriggerPlateType.Shop:
                    uiService.ShowShop();
                    break;

                case TriggerPlateType.TutorialBoat:
                    uiService.TransitionRoom(() => sessionService.BoardTutorialBoatAsync());
                    break;

                case TriggerPlateType.TutorialOldMan:
                    TalkToOldMan();
                    break;

                case TriggerPlateType.Dialogue:
                    uiService.PlayDialogue(dialogue);
                    break;
            }
        }

        private void TalkToOldMan()
        {
            switch (tutorialService.Step)
            {
                case TutorialStep.MeetOldMan:
                    uiService.PlayDialogue(meetDialogue, () => tutorialService.CompleteStep(TutorialStep.MeetOldMan));
                    break;

                case TutorialStep.DefeatEnemies:
                    uiService.PlayDialogue(notYetDialogue);
                    break;

                case TutorialStep.BackHome:
                    uiService.PlayDialogue(thanksDialogue, () => sessionService.FinishTutorialLandAsync(), fadeOut: true);
                    break;
            }
        }
        #endregion
    }
}