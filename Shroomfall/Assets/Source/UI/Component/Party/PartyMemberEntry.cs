using Contract.DTO.Feature.Party.Response;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Source.UI.Component.Party
{
    public class PartyMemberEntry : MonoBehaviour
    {
        #region Attributes
        [Header("Texts")]
        [SerializeField] private TMP_Text memberText;

        [Header("Class")]
        [SerializeField] private Image classIcon;

        [Header("Buttons")]
        [SerializeField] private UnityEngine.UI.Button kickButton;

        private string userId;
        private Action<string> onKick;
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void Awake()
        {
            kickButton.onClick.AddListener(() => onKick?.Invoke(userId));
        }

        private void OnDestroy()
        {
            kickButton.onClick.RemoveAllListeners();
        }

        public void Bind(
            PartyMemberDTO member,
            Sprite icon,
            string text,
            bool canKick,
            Action<string> onKick)
        {
            userId = member.UserID;
            this.onKick = onKick;
            memberText.text = text;
            classIcon.sprite = icon;
            kickButton.gameObject.SetActive(canKick);
        }
        #endregion
    }
}
