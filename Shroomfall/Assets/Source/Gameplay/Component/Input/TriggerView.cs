using Assets.Source.Core;
using Assets.Source.Enum;
using Assets.Source.Service;
using UnityEngine;

namespace Assets.Source.Gameplay.Component.Input
{
    public class TriggerView : MonoBehaviour
    {
        #region Attributes
        [SerializeField] private TriggerPlateType type;
        [SerializeField] private string hubRoomSpatialId;

        private SessionService sessionService;
        private UIService uiService;
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void Awake()
        {
            sessionService = ServiceProvider.Get<SessionService>();
            uiService = ServiceProvider.Get<UIService>();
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
            }
        }
        #endregion
    }
}