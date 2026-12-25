using Assets.Source.Core;
using Assets.Source.Service;
using Assets.Source.UI.Model;
using UnityEngine;

namespace Assets.Source.UI.Feature.Common
{
    [DefaultExecutionOrder(101)]
    public class MapView : MonoBehaviour
    {
        #region Attributes
        [Header("Root")]
        [SerializeField] private GameObject canvas;

        [Header("Markers")]
        [SerializeField] private RectTransform playerMarker;
        [SerializeField] private RoomMapModel[] rooms;

        private UIService uiService;
        private GameService gameService;
        private PlayerService playerService;
        private EntityService entityService;
        private Camera mainCamera;
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void Awake()
        {
            uiService = ServiceProvider.Get<UIService>();
            gameService = ServiceProvider.Get<GameService>();
            playerService = ServiceProvider.Get<PlayerService>();
            entityService = ServiceProvider.Get<EntityService>();
            mainCamera = Camera.main;

            // UI Service
            uiService.OnMapToggle += OnMapToggle;

            // Only rooms listed here can open the map
            foreach (RoomMapModel room in rooms)
                uiService.MapRoomIds.Add(room.RoomId);

            canvas.SetActive(false);
        }

        private void OnDestroy()
        {
            // UI Service
            uiService.OnMapToggle -= OnMapToggle;
        }

        private void LateUpdate()
        {
            if (!uiService.IsMapOpen)
                return;

            var player = entityService.GetView(playerService.Runtime?.Id);
            if (player == null)
                return;

            // The canvas is Screen Space - Overlay, where UI positions are screen pixels
            playerMarker.position = (Vector2)mainCamera.WorldToScreenPoint(player.transform.position);
        }

        private void OnMapToggle()
        {
            canvas.SetActive(uiService.IsMapOpen);

            foreach (RoomMapModel room in rooms)
                room.Root.SetActive(room.RoomId == gameService.CurrentRoomId);
        }
        #endregion
    }
}
