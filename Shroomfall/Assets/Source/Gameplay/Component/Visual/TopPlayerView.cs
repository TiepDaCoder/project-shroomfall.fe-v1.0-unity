using Assets.Source.Core;
using Assets.Source.Data;
using Assets.Source.Service;
using Assets.Source.Utility;
using Contract.DTO.Feature.Game.Response;
using Contract.Enum.EntityDomain;
using System;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;

namespace Assets.Source.Gameplay.Component.Visual
{
    public class TopPlayerView : MonoBehaviour
    {
        #region Attributes
        [Header("Ranking")]
        [Tooltip("Player definition id (witch, berserker, knight, archer). Empty = any class")]
        [SerializeField] private string classId;
        [SerializeField, Range(1, PlayerService.TOP_PLAYER_RANKS)] private int top = 1;
        [SerializeField] private TopPlayerType type;

        [Header("View")]
        [Tooltip("Child object holding the visual and texts. Hidden while this rank has no player")]
        [SerializeField] private GameObject content;
        [SerializeField] private VisualView visualView;
        [SerializeField] private TMP_Text classText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text experienceText;
        [Tooltip("Only used by the Money type")]
        [SerializeField] private TMP_Text moneyText;

        [Header("Data")]
        [SerializeField] private EntityCatalogSO entityCatalog;

        private LocalizeService localizeService;
        private DefinitionService definitionService;
        private TopPlayerDTO player;
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void Awake()
        {
            localizeService = ServiceProvider.Get<LocalizeService>();
            definitionService = ServiceProvider.Get<DefinitionService>();

            // Services
            localizeService.OnLocaleChanged += RefreshTexts;

            content.SetActive(false);
        }

        private void Start()
        {
            AsyncHelper.Run(LoadAsync);
        }

        private void OnDestroy()
        {
            // Services
            localizeService.OnLocaleChanged -= RefreshTexts;
        }

        private async Task LoadAsync()
        {
            try
            {
                var players = await ServiceProvider.Get<PlayerService>().FetchTopPlayersAsync(classId, type);

                // The room may be gone by now, or have fewer players than ranks
                if (this == null || players == null || players.Count < top)
                    return;

                Show(players[top - 1]);
            }
            catch (Exception ex)
            {
                // Decoration only: stay hidden instead of bothering the player
                Debug.LogWarning($"Top player could not be loaded: {ex.Message}");
            }
        }

        private void Show(
            TopPlayerDTO dto)
        {
            player = dto;

            // Animators only take a pose while active
            content.SetActive(true);

            entityCatalog.TryGet(dto.PlayerAppearance.SkinID, out var entity);
            visualView.ApplyAppearance(entity, ColorHelper.ToColor(dto.PlayerAppearance.SkinColor), dto.PlayerName);
            visualView.ApplyLayers(ServiceProvider.Get<EntityService>().ResolveLayers(dto.PlayerAppearance));

            RefreshTexts();
        }

        private void RefreshTexts()
        {
            if (player == null)
                return;

            classText.text = definitionService.GetLocalizedText(
                definitionService.GetEntityDefinition(player.PlayerDefinitionID)?.Presentation?.LocalizedText?.NameKey);
            levelText.text = string.Format(localizeService.Get("party-member-icon.level"), player.CurrentLevel);

            // The fraction of Experience is the progress to the next level
            int progress = Mathf.FloorToInt((player.Experience - player.CurrentLevel) * 100f);
            experienceText.text = string.Format(localizeService.Get("top-player.experience"), progress);

            if (moneyText != null)
                moneyText.text = player.CurrentMoney?.ToString() ?? string.Empty;
        }
        #endregion
    }
}
