using Assets.Source.Core;
using Assets.Source.Data;
using Assets.Source.Service;
using Assets.Source.UI.Component.Customize;
using Assets.Source.UI.Component.Shared;
using Assets.Source.UI.Model;
using Assets.Source.Utility;
using Contract;
using Contract.DTO.Definition.EntityDomain.Component;
using Contract.DTO.Runtime.EntityDomain.Component;
using Contract.Enum.EntityDomain;
using Contract.Enum.MetaDomain.Effect;
using Contract.Enum.MetaDomain.Item;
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
        private const float EXAMPLE_WEAPON_DAMAGE = 10f;
        private const string HIGHLIGHT_COLOR = "#FFD34D";

        private static readonly AttributeType[] damageTypes =
        {
            AttributeType.PhysicalDamage,
            AttributeType.FireDamage,
            AttributeType.IceDamage,
            AttributeType.EarthDamage,
            AttributeType.DarkDamage,
            AttributeType.LightDamage,
        };

        [Header("Root")]
        [SerializeField] private GameObject canvas;

        [Header("Data")]
        [SerializeField] private EntityCatalogSO entityCatalog;

        [Header("Target")]
        [SerializeField] private List<AttributeUIModel> attributeUis = new();
        [SerializeField] private EntityPreviewView preview;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text pageText;

        [Header("Attacker")]
        [SerializeField] private Scroll damageTypeScroll;
        [SerializeField] private TMP_Text weaponLabel;
        [SerializeField] private TMP_InputField weaponInput;
        [SerializeField] private TMP_Text powerLabel;
        [SerializeField] private TMP_InputField powerInput;
        [SerializeField] private TMP_Text penetrationLabel;
        [Tooltip("In percent")][SerializeField] private TMP_InputField penetrationInput;

        [Header("Steps")]
        [SerializeField] private TMP_Text rawText;
        [SerializeField] private TMP_Text resistanceText;
        [SerializeField] private TMP_Text damageText;
        [SerializeField] private TMP_Text criticalText;
        [SerializeField] private TMP_Text blockText;
        [SerializeField] private TMP_Text resultText;

        [Header("Buttons")]
        [SerializeField] private Button closeButton;
        [SerializeField] private Button previousButton;
        [SerializeField] private Button nextButton;

        private UIService uiService;
        private PlayerService playerService;
        private DefinitionService definitionService;
        private LocalizeService localizeService;

        private List<EntityDefinitionDTO> creatures = new();
        private int pageIndex;

        private AttributeType damageType = AttributeType.PhysicalDamage;
        private float weapon;
        private float power;
        private float penetration;
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void Awake()
        {
            uiService = ServiceProvider.Get<UIService>();
            playerService = ServiceProvider.Get<PlayerService>();
            definitionService = ServiceProvider.Get<DefinitionService>();
            localizeService = ServiceProvider.Get<LocalizeService>();

            // Services
            uiService.OnGalleryRequested += Open;
            uiService.OnCloseAllPopupsRequested += Close;
            uiService.OnGlobalInteractableChanged += SetInteractable;
            definitionService.OnChanged += LoadCreatures;
            localizeService.OnLocaleChanged += InitializeDamageTypes;
            localizeService.OnLocaleChanged += RenderPage;

            // Buttons
            closeButton.onClick.AddListener(Close);
            previousButton.onClick.AddListener(() => GoToPage(pageIndex - 1));
            nextButton.onClick.AddListener(() => GoToPage(pageIndex + 1));

            // Attacker
            InitializeDamageTypes();
            damageTypeScroll.OnValueChanged += OnDamageTypeChanged;
            weaponInput.contentType = TMP_InputField.ContentType.DecimalNumber;
            powerInput.contentType = TMP_InputField.ContentType.DecimalNumber;
            penetrationInput.contentType = TMP_InputField.ContentType.DecimalNumber;
            weaponInput.onValueChanged.AddListener(OnWeaponChanged);
            powerInput.onValueChanged.AddListener(OnPowerChanged);
            penetrationInput.onValueChanged.AddListener(OnPenetrationChanged);

            canvas.SetActive(false);
        }

        private void OnDestroy()
        {
            // Services
            uiService.OnGalleryRequested -= Open;
            uiService.OnCloseAllPopupsRequested -= Close;
            uiService.OnGlobalInteractableChanged -= SetInteractable;
            definitionService.OnChanged -= LoadCreatures;
            localizeService.OnLocaleChanged -= InitializeDamageTypes;
            localizeService.OnLocaleChanged -= RenderPage;

            // Buttons
            closeButton.onClick.RemoveAllListeners();
            previousButton.onClick.RemoveAllListeners();
            nextButton.onClick.RemoveAllListeners();

            // Attacker
            damageTypeScroll.OnValueChanged -= OnDamageTypeChanged;
            weaponInput.onValueChanged.RemoveListener(OnWeaponChanged);
            powerInput.onValueChanged.RemoveListener(OnPowerChanged);
            penetrationInput.onValueChanged.RemoveListener(OnPenetrationChanged);
        }

        public void Open()
        {
            canvas.SetActive(true);
            weapon = EXAMPLE_WEAPON_DAMAGE;
            weaponInput.SetTextWithoutNotify(weapon.ToString("0.#"));
            LoadMyStats();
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

            RenderCalculator();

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

        #region Attacker
        private void InitializeDamageTypes()
        {
            damageTypeScroll.SetValues(damageTypes
                .Select(x => new ScrollValue { ID = x.ToString(), Name = Text($"type-{x.ToString().ToLowerInvariant()}") })
                .ToList());
            damageTypeScroll.SetCurrentByID(damageType.ToString());
        }

        private void OnDamageTypeChanged(
            string id)
        {
            damageType = System.Enum.Parse<AttributeType>(id);

            // Every element has its own power and penetration
            LoadMyStats();
            RenderCalculator();
        }

        private void OnWeaponChanged(
            string value)
        {
            weapon = Mathf.Max(0f, ParseNumber(value));
            RenderSteps();
        }

        private void OnPowerChanged(
            string value)
        {
            power = Mathf.Max(0f, ParseNumber(value));
            RenderSteps();
        }

        private void OnPenetrationChanged(
            string value)
        {
            penetration = Mathf.Clamp01(ParseNumber(value) / 100f);
            RenderSteps();
        }

        // Empty or half-typed text counts as 0
        private static float ParseNumber(
            string value)
        {
            return float.TryParse(value, out var number) ? number : 0f;
        }

        private void LoadMyStats()
        {
            var cores = playerService.Runtime?.Components?.OfType<CharacteristicInstanceDTO>().FirstOrDefault()?.Cores;
            power = cores?.FirstOrDefault(x => x.AttributeType == DamageFormula.PowerOf(damageType))?.Value ?? 0f;
            penetration = cores?.FirstOrDefault(x => x.AttributeType == DamageFormula.PenetrationOf(damageType))?.Value ?? 0f;
            powerInput.SetTextWithoutNotify(power.ToString("0.#"));
            penetrationInput.SetTextWithoutNotify((penetration * 100f).ToString("0.#"));
        }
        #endregion

        #region Calculator
        private void RenderCalculator()
        {
            RenderLabels();
            RenderAttributes();
            RenderSteps();
        }

        private void RenderLabels()
        {
            // The icon instead of the name: long names push the input off its row
            string element = $"<sprite name=\"{damageType.ToString().Replace("Damage", "").ToLowerInvariant()}-element\">";
            weaponLabel.text = Text("weapon-label", element);
            powerLabel.text = Text("power-label", element);
            penetrationLabel.text = Text("penetration-label", element);
        }

        private void RenderAttributes()
        {
            var resistanceType = DamageFormula.ResistanceOf(damageType);
            foreach (var ui in attributeUis)
            {
                string value = TargetValue(ui.Type).ToString("0.##");
                ui.ValueText.text = ui.Type == resistanceType ? $"<color={HIGHLIGHT_COLOR}>{value}</color>" : value;
            }
        }

        private void RenderSteps()
        {
            if (creatures.Count == 0)
            {
                foreach (var text in new[] { rawText, resistanceText, damageText, criticalText, blockText, resultText })
                    text.text = string.Empty;
                return;
            }

            float resistance = TargetValue(DamageFormula.ResistanceOf(damageType));
            float effectiveResistance = DamageFormula.EffectiveResistance(resistance, penetration);
            float mitigation = DamageFormula.Mitigation(effectiveResistance);
            float raw = DamageFormula.Raw(power, EffectType.Flat, weapon);
            float damage = raw * mitigation;
            float critical = damage * Constraint.CRITICAL_DAMAGE_VALUE;

            rawText.text = Text("formula-raw", power, weapon, raw);
            resistanceText.text = Text("formula-resistance", Percent(resistance), Percent(penetration), Percent(effectiveResistance));
            damageText.text = $"{raw:0.#} x {Percent(mitigation)} = <b>{damage:0.#}</b>";
            criticalText.text = $"{damage:0.#} x {Constraint.CRITICAL_DAMAGE_VALUE:0.##} = <b>{critical:0.#}</b>";
            blockText.text = Text("formula-block", Percent(TargetValue(AttributeType.BlockChance)));
            resultText.text = damage > 0f
                ? Text("result-hits", HitsToDefeat(damage), HitsToDefeat(critical))
                : Text("result-no-damage");
        }

        private int HitsToDefeat(
            float damage)
        {
            // The small margin keeps float noise from adding a hit when the division is exact
            return Mathf.Max(1, Mathf.CeilToInt(TargetValue(AttributeType.Health) / damage - 0.0001f));
        }

        private string Text(
            string key,
            params object[] values)
        {
            return string.Format(localizeService.Get($"gallery-view.{key}"), values);
        }

        private static string Percent(
            float value)
        {
            return $"{value * 100f:0.#}%";
        }

        private float TargetValue(
            AttributeType type)
        {
            if (creatures.Count == 0)
                return 0f;

            var attribute = creatures[pageIndex].Components?.OfType<CharacteristicDefinitionDTO>().FirstOrDefault()?
                .AttributeValues?.FirstOrDefault(x => x.Type == type);
            return attribute != null ? SpawnValue(attribute) : 0f;
        }

        // Creatures always spawn at the default level; clamped like the server does
        private static float SpawnValue(
            AttributeValueDTO attribute)
        {
            var growth = attribute.AttributeGrowthValues?.FirstOrDefault(x => x.Level == Constraint.DEFAULT_CHARACTERISTIC_LEVEL);
            return Mathf.Clamp(attribute.BaseValue + (growth?.GrowthValue ?? 0f), attribute.Min, attribute.Max);
        }

        #endregion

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
