using Assets.Source.Core;
using Assets.Source.Service;
using TMPro;
using UnityEngine;

namespace Assets.Source.UI.Component.Shared
{
    [RequireComponent(typeof(TMP_Text))]
    public class VersionLabel : MonoBehaviour
    {
        #region Attributes
        private const string LabelKey = "version-label.label";

        private TMP_Text text;
        private LocalizeService localizeService;
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void Start()
        {
            text = GetComponent<TMP_Text>();
            localizeService = ServiceProvider.Get<LocalizeService>();
            localizeService.OnLocaleChanged += Refresh;

            Refresh();
        }

        private void OnDestroy()
        {
            if (localizeService != null)
                localizeService.OnLocaleChanged -= Refresh;
        }

        private void Refresh()
        {
            text.text = $"{localizeService.Get(LabelKey)}: v{Application.version}";
        }
        #endregion
    }
}
