using Assets.Source.Core;
using Assets.Source.Data;
using Assets.Source.Service;
using Assets.Source.UI.Component.Shared;
using Assets.Source.Utility;
using Contract.DTO.Definition.EntityDomain.Component;
using Contract.Enum.EntityDomain;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Source.UI.Feature.Common
{
    public class GalleryView : MonoBehaviour
    {
        #region Attributes
        [Header("Root")]
        [SerializeField] private GameObject canvas;

        [Header("Data")]
        [SerializeField] private EntityCatalogSO entityCatalog;

        [Header("Page")]
        [SerializeField] private EntityPreviewView preview;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text pageText;

        [Header("Buttons")]
        [SerializeField] private Button closeButton;
        [SerializeField] private Button previousButton;
        [SerializeField] private Button nextButton;

        private UIService uiService;
        private DefinitionService definitionService;
        private LocalizeService localizeService;

        private List<EntityDefinitionDTO> creatures = new();
        private int pageIndex;
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void Awake()
        {
            uiService = ServiceProvider.Get<UIService>();
            definitionService = ServiceProvider.Get<DefinitionService>();
            localizeService = ServiceProvider.Get<LocalizeService>();

            // Services
            uiService.OnGalleryRequested += Open;
            uiService.OnCloseAllPopupsRequested += Close;
            uiService.OnGlobalInteractableChanged += SetInteractable;
            definitionService.OnChanged += LoadCreatures;
            localizeService.OnLocaleChanged += RenderPage;

            // Buttons
            closeButton.onClick.AddListener(Close);
            previousButton.onClick.AddListener(() => GoToPage(pageIndex - 1));
            nextButton.onClick.AddListener(() => GoToPage(pageIndex + 1));

            canvas.SetActive(false);
        }

        private void OnDestroy()
        {
            // Services
            uiService.OnGalleryRequested -= Open;
            uiService.OnCloseAllPopupsRequested -= Close;
            uiService.OnGlobalInteractableChanged -= SetInteractable;
            definitionService.OnChanged -= LoadCreatures;
            localizeService.OnLocaleChanged -= RenderPage;

            // Buttons
            closeButton.onClick.RemoveAllListeners();
            previousButton.onClick.RemoveAllListeners();
            nextButton.onClick.RemoveAllListeners();
        }

        public void Open()
        {
            canvas.SetActive(true);
            LoadCreatures();
        }

        public void Close()
        {
            canvas.SetActive(false);
        }

        private void SetInteractable(
            bool interactable)
        {
            closeButton.interactable = interactable;
            previousButton.interactable = interactable && pageIndex > 0;
            nextButton.interactable = interactable && pageIndex < creatures.Count - 1;
        }

        private void LoadCreatures()
        {
            // Only creatures with catalog art and an icon are real in-game ones; dummies have no icon
            creatures = definitionService.GetEntityDefinitions(EntityType.Creature)
                .Where(x => entityCatalog.TryGet(x.Id, out _) && TryGetIcon(x, out _))
                .OrderBy(x => x.Id)
                .ToList();

            GoToPage(pageIndex);
        }

        private void GoToPage(
            int index)
        {
            pageIndex = Mathf.Clamp(index, 0, Mathf.Max(0, creatures.Count - 1));
            RenderPage();
        }

        private void RenderPage()
        {
            if (!canvas.activeSelf)
                return;

            bool hasPage = creatures.Count > 0;
            preview.gameObject.SetActive(hasPage);
            icon.enabled = false;
            previousButton.interactable = pageIndex > 0;
            nextButton.interactable = pageIndex < creatures.Count - 1;
            pageText.text = hasPage ? $"{pageIndex + 1}/{creatures.Count}" : "0/0";

            if (!hasPage)
            {
                nameText.text = string.Empty;
                descriptionText.text = string.Empty;
                return;
            }

            var definition = creatures[pageIndex];
            entityCatalog.TryGet(definition.Id, out var asset);

            // Preview: idle facing down, tinted with the creature's default skin color
            var appearance = definition.Components?.OfType<AppearanceDefinitionDTO>().FirstOrDefault();
            var skinColor = appearance != null ? ColorHelper.ToColor(appearance.SkinColor) : Color.white;
            preview.Apply(asset, skinColor, EntityDirection.DOWN);

            if (TryGetIcon(definition, out var sprite))
            {
                icon.sprite = sprite;
                icon.enabled = true;
            }

            // Texts: fall back to the id while a creature has no localized name yet
            var text = definition.Presentation?.LocalizedText;
            var name = definitionService.GetLocalizedText(text?.NameKey);
            nameText.text = (string.IsNullOrEmpty(name) ? definition.Id : name).ToLowerInvariant();
            descriptionText.text = definitionService.GetLocalizedText(text?.DescriptionKey);
        }

        private bool TryGetIcon(
            EntityDefinitionDTO definition,
            out Sprite sprite)
        {
            var iconId = string.IsNullOrWhiteSpace(definition.Presentation?.IconID) ? definition.Id : definition.Presentation.IconID;
            sprite = entityCatalog.TryGet(iconId, out var asset) ? asset.icon : null;
            return sprite != null;
        }
        #endregion
    }
}
