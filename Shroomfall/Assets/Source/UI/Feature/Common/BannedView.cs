using Assets.Source.Core;
using Assets.Source.Service;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Source.UI.Feature.Common
{
    public class BannedView : MonoBehaviour
    {
        #region Attributes
        [Header("Root")]
        [SerializeField] private GameObject canvas;

        [Header("Buttons")]
        [SerializeField] private Button closeButton;

        private UIService uiService;
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void Awake()
        {
            uiService = ServiceProvider.Get<UIService>();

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

        public void Open()
        {
            canvas.SetActive(true);
        }

        public void Close()
        {
            canvas.SetActive(false);
        }
        #endregion
    }
}
