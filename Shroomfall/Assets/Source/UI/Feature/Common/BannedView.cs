using Assets.Source.Core;
using Assets.Source.Service;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Source.UI.Feature.Common
{
    public class BannedView : MonoBehaviour
    {
        #region Attributes
        [Header("Root")]
        [SerializeField] private GameObject canvas;

        [Header("Reason")]
        [SerializeField] private TMP_Text reasonText;

        [Header("Buttons")]
        [SerializeField] private Button closeButton;

        private UIService uiService;
        private string defaultReasonText;
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void Awake()
        {
            uiService = ServiceProvider.Get<UIService>();
            defaultReasonText = reasonText != null ? reasonText.text : null;

            // Services
            uiService.OnBannedRequested += Open;
            uiService.OnCloseAllPopupsRequested += Close;

            // Buttons
            closeButton.onClick.AddListener(Close);

            canvas.SetActive(false);
        }

        private void OnDestroy()
        {
            // Services
            uiService.OnBannedRequested -= Open;
            uiService.OnCloseAllPopupsRequested -= Close;

            // Buttons
            closeButton.onClick.RemoveAllListeners();
        }

        public void Open(
            string reason)
        {
            // The moderator's note when there is one, otherwise the default text from the prefab
            if (reasonText != null)
                reasonText.text = string.IsNullOrWhiteSpace(reason) ? defaultReasonText : reason;

            canvas.SetActive(true);
        }

        public void Close()
        {
            canvas.SetActive(false);
        }
        #endregion
    }
}
