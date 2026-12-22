using Assets.Source.Core;
using Assets.Source.Service;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Source.UI.Component.Party
{
    public class PartyMemberIcon : MonoBehaviour
    {
        #region Attributes
        [SerializeField] private Image classIcon;
        [SerializeField] private TMP_Text levelText;

        private LocalizeService localizeService;
        private int level;
        #endregion

        #region Methods
        private void Awake()
        {
            localizeService = ServiceProvider.Get<LocalizeService>();
            localizeService.OnLocaleChanged += RefreshLevel;
        }

        private void OnDestroy()
        {
            if (localizeService != null)
                localizeService.OnLocaleChanged -= RefreshLevel;
        }

        public void Bind(
            Sprite icon,
            int level)
        {
            this.level = level;
            classIcon.sprite = icon;
            RefreshLevel();
        }

        private void RefreshLevel()
        {
            // Bind can run before Awake: icons built under a hidden row don't wake until it shows
            localizeService ??= ServiceProvider.Get<LocalizeService>();
            levelText.text = string.Format(localizeService.Get("party-member-icon.level"), level);
        }
        #endregion
    }
}
