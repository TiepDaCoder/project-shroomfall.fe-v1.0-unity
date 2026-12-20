using Assets.Source.Core;
using Assets.Source.Service;
using Assets.Source.UI.Component.Shared;
using Assets.Source.UI.Model;
using Assets.Source.Utility;
using Contract.Enum.EntityDomain;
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

        private UIService uiService;
        private SessionService sessionService;

        private string sessionId;
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void Awake()
        {
            uiService = ServiceProvider.Get<UIService>();
            sessionService = ServiceProvider.Get<SessionService>();

            // Buttons
            loadButton.onClick.AddListener(OnLoadClicked);
        }

        private void OnLoadClicked()
        {
            if (string.IsNullOrEmpty(sessionId))
                return;

            AsyncHelper.Run(uiService, async () =>
            {
                await sessionService.LoadSession(sessionId);
            });
        }

        public void Bind(
            SessionEntryModel model)
        {
            sessionId = model.SessionId;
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