using Assets.Source.Core;
using Assets.Source.Service;
using Contract;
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
        [SerializeField] private TMP_Text runNameText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text memberCountText;

        [Header("Members")]
        [SerializeField] private Transform memberContent;
        [SerializeField] private PartyMemberIcon memberIconPrefab;

        [Header("Buttons")]
        [SerializeField] private UnityEngine.UI.Button joinButton;

        private LocalizeService localizeService;
        private string code;
        private Action<string> onJoin;
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void Awake()
        {
            localizeService = ServiceProvider.Get<LocalizeService>();
            localizeService.OnLocaleChanged += RefreshCode;
            joinButton.onClick.AddListener(() => onJoin?.Invoke(code));
        }

        private void OnDestroy()
        {
            if (localizeService != null)
                localizeService.OnLocaleChanged -= RefreshCode;
            joinButton.onClick.RemoveAllListeners();
        }

        private void RefreshCode()
        {
            // Bind can run before Awake: rows built under a hidden list don't wake until it shows
            localizeService ??= ServiceProvider.Get<LocalizeService>();
            codeText.text = string.Format(localizeService.Get("party-entry.code"), code);
        }

        public void Bind(
            PartyDTO party,
            string runName,
            string levelLabel,
            Func<string, Sprite> classIcon,
            bool canJoin,
            Action<string> onJoin)
        {
            code = party.Code;
            this.onJoin = onJoin;
            RefreshCode();
            runNameText.text = runName;
            levelText.text = levelLabel;
            memberCountText.text = $"{party.Members.Count}/{Constraint.PARTY_MAX_MEMBERS}";
            joinButton.interactable = canJoin;

            for (int i = memberContent.childCount - 1; i >= 0; i--)
                Destroy(memberContent.GetChild(i).gameObject);
            foreach (var member in party.Members)
                Instantiate(memberIconPrefab, memberContent).Bind(classIcon(member.EntityDefinitionID), member.Level);
        }

        public void SetInteractable(
            bool interactable)
        {
            joinButton.interactable = interactable;
        }
        #endregion
    }
}
