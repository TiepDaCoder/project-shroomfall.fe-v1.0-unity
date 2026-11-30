using Assets.Source.Core;
using Assets.Source.Enum;
using Assets.Source.Service;
using Assets.Source.Utility;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Assets.Source.UI.Feature.Common
{
    public class ReportView : MonoBehaviour
    {
        #region Attributes
        [Header("Root")]
        [SerializeField] private GameObject canvas;
        [SerializeField] private GameObject panel;

        [Header("Panel")]
        [SerializeField] private RawImage capturedImage;
        [SerializeField] private TMP_Text targetIdText;
        [SerializeField] private TMP_InputField descriptionField;
        [SerializeField] private Button sendButton;
        [SerializeField] private Button closeButton;

        [Header("Capture")]
        [SerializeField] private int jpgQuality = 85;

        private UIService uiService;
        private CursorService cursorService;
        private EntityService entityService;
        private PlayerService playerService;

        private Texture2D captureTexture;
        private byte[] captureBytes;
        private string targetId;
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void Awake()
        {
            uiService = ServiceProvider.Get<UIService>();
            cursorService = ServiceProvider.Get<CursorService>();
            entityService = ServiceProvider.Get<EntityService>();
            playerService = ServiceProvider.Get<PlayerService>();

            // Services
            uiService.OnReportRequested += Open;
            uiService.OnCloseAllPopupsRequested += Close;
            uiService.OnGlobalInteractableChanged += SetInteractable;

            // Buttons
            sendButton.onClick.AddListener(Send);
            closeButton.onClick.AddListener(Close);

            canvas.SetActive(false);
        }

        private void OnDestroy()
        {
            // Services
            uiService.OnReportRequested -= Open;
            uiService.OnCloseAllPopupsRequested -= Close;
            uiService.OnGlobalInteractableChanged -= SetInteractable;

            // Buttons
            sendButton.onClick.RemoveAllListeners();
            closeButton.onClick.RemoveAllListeners();

            Close();
        }

        private void Update()
        {
            if (!uiService.IsReportCapturing)
                return;

            var mouse = Mouse.current;
            var keyboard = Keyboard.current;

            if ((keyboard != null && keyboard.escapeKey.wasPressedThisFrame) ||
                (mouse != null && mouse.rightButton.wasPressedThisFrame))
            {
                Close();
                return;
            }

            if (mouse == null || !mouse.leftButton.wasPressedThisFrame || IsPointerOverControl(mouse.position.ReadValue()))
                return;

            Camera mainCamera = Camera.main;
            if (mainCamera == null)
                return;

            Vector3 screenMouse = mouse.position.ReadValue();
            screenMouse.z = Mathf.Abs(mainCamera.transform.position.z);
            Vector2 worldMouse = mainCamera.ScreenToWorldPoint(screenMouse);
            string id = entityService.FindPlayerAt(worldMouse);

            if (string.IsNullOrEmpty(id) || id == playerService.Runtime?.Id)
                return;

            StartCoroutine(Capture(id));
        }

        private static bool IsPointerOverControl(
            Vector2 screenPosition)
        {
            if (EventSystem.current == null)
                return false;

            var results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = screenPosition }, results);

            foreach (RaycastResult result in results)
            {
                if (result.gameObject.GetComponentInParent<Selectable>() != null)
                    return true;
            }

            return false;
        }

        public void Open()
        {
            canvas.SetActive(true);
            panel.SetActive(false);

            uiService.IsReportCapturing = true;
            cursorService.LockCursor(CursorType.Camera);
        }

        public void Close()
        {
            StopCapturing();
            StopAllCoroutines();

            if (canvas != null)
                canvas.SetActive(false);

            if (captureTexture != null)
                Destroy(captureTexture);

            captureTexture = null;
            captureBytes = null;
            targetId = null;
        }

        private void StopCapturing()
        {
            if (!uiService.IsReportCapturing)
                return;

            uiService.IsReportCapturing = false;
            cursorService.UnlockCursor();
        }

        private void SetInteractable(
            bool interactable)
        {
            sendButton.interactable = interactable;
            closeButton.interactable = interactable;
            descriptionField.interactable = interactable;
        }

        private IEnumerator Capture(
            string id)
        {
            StopCapturing();

            // Hint is hidden for this frame, so the screenshot is clean
            yield return new WaitForEndOfFrame();

            captureTexture = ScreenCapture.CaptureScreenshotAsTexture();
            captureBytes = captureTexture.EncodeToJPG(jpgQuality);
            targetId = id;

            capturedImage.texture = captureTexture;
            targetIdText.text = id;
            descriptionField.text = string.Empty;
            panel.SetActive(true);
        }

        private void Send()
        {
            if (string.IsNullOrEmpty(targetId) || captureBytes == null)
                return;

            string id = targetId;
            string description = descriptionField.text.Trim();
            byte[] image = captureBytes;

            AsyncHelper.Run(uiService, async () =>
            {
                await playerService.ReportPlayerAsync(id, description, image);
                uiService.ShowToast(ToastType.Information, "Report sent successfully!");
                Close();
            });
        }
        #endregion
    }
}