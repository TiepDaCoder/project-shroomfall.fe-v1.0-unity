using Assets.Source.Core;
using Assets.Source.Service;
using UnityEngine;

namespace Assets.Source.Gameplay.Component.Visual
{
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(BoxCollider2D))]
    public class CameraBound : MonoBehaviour
    {
        #region Attributes
        private BoxCollider2D box;
        private Camera mainCamera;
        private UIService uiService;
        private float normalSize;
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            box = GetComponent<BoxCollider2D>();
            mainCamera = Camera.main;

            // The box only marks the area; keep it out of physics/trigger events
            box.enabled = false;

            if (mainCamera == null)
                return;

            normalSize = mainCamera.orthographicSize;
            uiService = ServiceProvider.Get<UIService>();
            uiService.OnMapToggle += OnMapToggle;
        }

        private void OnDestroy()
        {
            if (uiService != null)
                uiService.OnMapToggle -= OnMapToggle;
        }

        private void LateUpdate()
        {
            if (mainCamera == null)
                return;

            // shortcut: ignores rotation of this object, fine for axis-aligned room bounds
            Vector2 center = transform.TransformPoint(box.offset);
            Vector2 size = Vector2.Scale(box.size, transform.lossyScale);
            float halfW = Mathf.Abs(size.x) / 2f;
            float halfH = Mathf.Abs(size.y) / 2f;

            float camHeight = mainCamera.orthographicSize;
            float camWidth = camHeight * mainCamera.aspect;

            Vector3 pos = mainCamera.transform.position;
            pos.x = ClampAxis(pos.x, center.x, halfW, camWidth);
            pos.y = ClampAxis(pos.y, center.y, halfH, camHeight);
            mainCamera.transform.position = pos;
        }
        #endregion

        #region Methods
        // The map is the camera zoomed out until the whole room fits
        private void OnMapToggle()
        {
            Vector2 size = Vector2.Scale(box.size, transform.lossyScale);
            float roomSize = Mathf.Max(Mathf.Abs(size.y), Mathf.Abs(size.x) / mainCamera.aspect) / 2f;

            mainCamera.orthographicSize = uiService.IsMapOpen ? Mathf.Max(normalSize, roomSize) : normalSize;
        }

        private static float ClampAxis(float value, float center, float halfBound, float halfView)
        {
            if (halfBound <= halfView)
                return center;

            return Mathf.Clamp(value, center - halfBound + halfView, center + halfBound - halfView);
        }
        #endregion
    }
}
