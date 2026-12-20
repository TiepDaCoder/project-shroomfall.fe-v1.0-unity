using Contract.DTO.Feature.Party.Response;
using System;
using TMPro;
using UnityEngine;

namespace Assets.Source.UI.Component.Party
{
    public class PartyEntry : MonoBehaviour
    {
        #region Attributes
        [Header("Texts")]
        [SerializeField] private TMP_Text codeText;
        [SerializeField] private TMP_Text summaryText;

        [Header("Buttons")]
        [SerializeField] private UnityEngine.UI.Button joinButton;

        private string code;
        private Action<string> onJoin;
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void Awake()
        {
            joinButton.onClick.AddListener(() => onJoin?.Invoke(code));
        }

        private void OnDestroy()
        {
            joinButton.onClick.RemoveAllListeners();
        }

        public void Bind(
            PartyDTO party,
            string summary,
            bool canJoin,
            Action<string> onJoin)
        {
            code = party.Code;
            this.onJoin = onJoin;
            codeText.text = party.Code;
            summaryText.text = summary;
            joinButton.interactable = canJoin;
        }

        public void SetInteractable(
            bool interactable)
        {
            joinButton.interactable = interactable;
        }
        #endregion
    }
}
