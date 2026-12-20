using Assets.Source.Core;
using Assets.Source.Service;
using Contract.DTO.Feature.Party.Response;
using Contract.Enum.WorldDomain;
using System.Linq;
using TMPro;
using UnityEngine;

namespace Assets.Source.UI.Feature.HUD
{
    public class RunView : MonoBehaviour
    {
        #region Attributes
        [Header("Root")]
        [SerializeField] private GameObject root;

        [Header("Texts")]
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text bossText;
        [SerializeField] private TMP_Text exitText;
        [SerializeField] private TMP_Text statusText;

        private PartyService partyService;
        private PlayerService playerService;
        private LocalizeService localizeService;

        private PartyDTO party;
        private float receivedAt;
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void Awake()
        {
            partyService = ServiceProvider.Get<PartyService>();
            playerService = ServiceProvider.Get<PlayerService>();
            localizeService = ServiceProvider.Get<LocalizeService>();

            partyService.OnPartyChanged += OnPartyChanged;
            OnPartyChanged();
        }

        private void OnDestroy()
        {
            partyService.OnPartyChanged -= OnPartyChanged;
        }

        private void OnPartyChanged()
        {
            party = partyService.Current;
            receivedAt = Time.unscaledTime;
            root.SetActive(party != null && party.State == PartyState.Running);
        }

        private void Update()
        {
            if (!root.activeSelf || party == null)
                return;

            // Countdowns arrive only when they start or stop, so they run down locally in between
            float elapsed = Time.unscaledTime - receivedAt;
            var me = party.Members.FirstOrDefault(m => m.PlayerInstanceID == playerService.Runtime?.Id);

            levelText.text = string.Format(localizeService.Get("run-hud.level"), party.CurrentLevel, party.FinalLevel);
            bossText.text = string.Format(localizeService.Get("run-hud.bosses"), party.BossesRemaining);

            float? exit = party.ExitCountdown ?? me?.ExitRemaining;
            exitText.text = exit.HasValue
                ? string.Format(localizeService.Get("run-hud.exit-countdown"), Mathf.Max(0f, exit.Value - elapsed))
                : party.BossesRemaining == 0 ? localizeService.Get("run-hud.exit-open") : "";

            if (me == null || !me.IsDowned)
                statusText.text = "";
            else if (me.ReviveRemaining.HasValue)
                statusText.text = string.Format(localizeService.Get("run-hud.revive"), Mathf.Max(0f, me.ReviveRemaining.Value - elapsed));
            else
                statusText.text = localizeService.Get("run-hud.downed");
        }
        #endregion
    }
}
