using Assets.Source.Core;
using Assets.Source.Data;
using Assets.Source.Service;
using Assets.Source.UI.Component.Effect;
using Assets.Source.UI.Model;
using Contract;
using Contract.DTO.Definition.EntityDomain.Component;
using Contract.DTO.Runtime.EntityDomain.Component;
using Contract.Enum.MetaDomain.Effect;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Source.UI.Feature.HUD
{
    public class CharacteristicView : MonoBehaviour, IHUDView
    {
        #region Attributes
        [Header("Root")]
        [SerializeField] private GameObject root;

        [Header("Attributes")]
        [SerializeField] private List<AttributeUIModel> attributeUis;

        [Header("Health")]
        [SerializeField] private Image healthBar;
        [SerializeField] private TMP_Text healthText;

        [Header("Energy")]
        [SerializeField] private Image energyBar;
        [SerializeField] private TMP_Text energyText;

        [Header("Experience")]
        [SerializeField] private Image experienceBar;
        [SerializeField] private TMP_Text experienceText;

        [Header("Delta")]
        [SerializeField] private FloatingDeltaText deltaPrefab;
        [SerializeField] private RectTransform healthDeltaAnchor;
        [SerializeField] private RectTransform energyDeltaAnchor;

        [Header("Effects")]
        [SerializeField] private EffectCatalogSO effectCatalog;
        [SerializeField] private Transform effectContent;
        [SerializeField] private Image effectPrefab;

        private PlayerService playerService;
        private DefinitionService definitionService;

        private readonly Dictionary<AttributeType, TMP_Text> bindingMap = new();
        private readonly Dictionary<AttributeType, float> lastBarValues = new();

        // Remaining time counted down locally between server syncs; permanent effects aren't listed
        private readonly List<(TMP_Text text, float remaining)> effectTimers = new();
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void Awake()
        {
            playerService = ServiceProvider.Get<PlayerService>();
            definitionService = ServiceProvider.Get<DefinitionService>();

            // Player Service
            playerService.OnCharacteristicSync += CharacteristicSync;
            playerService.OnEffectSync += EffectSync;

            // Definition Service
            definitionService.OnChanged += CharacteristicSync;

            InitializeBindingMap();
            CharacteristicSync();
            EffectSync();

            root.SetActive(false);
        }

        private void OnDestroy()
        {
            // Player Service
            playerService.OnCharacteristicSync -= CharacteristicSync;
            playerService.OnEffectSync -= EffectSync;

            // Definition Service
            definitionService.OnChanged -= CharacteristicSync;

        }

        private void Update()
        {
            for (int i = 0; i < effectTimers.Count; i++)
            {
                var (text, remaining) = effectTimers[i];
                remaining = Mathf.Max(0f, remaining - Time.deltaTime);
                effectTimers[i] = (text, remaining);

                if (text != null)
                    text.text = FormatRemaining(remaining);
            }
        }

        #region HUD Action
        public void Show()
        {
            root.SetActive(true);
            CharacteristicSync();
        }

        public void Hide()
        {
            root.SetActive(false);
        }
        #endregion

        #region Initialization
        private void InitializeBindingMap()
        {
            if (attributeUis == null)
                return;

            bindingMap.Clear();
            foreach (var binding in attributeUis)
            {
                if (binding.ValueText == null)
                    continue;

                bindingMap.TryAdd(binding.Type, binding.ValueText);
            }
        }
        #endregion

        private void CharacteristicSync()
        {
            var runtime = playerService?.Runtime;
            if (runtime?.Components == null)
                return;

            // Get the runtime characteristic component.
            var characteristic = runtime.Components.OfType<CharacteristicInstanceDTO>().FirstOrDefault();
            if (characteristic == null)
                return;

            // Get the entity definition.
            var entityDefinition = definitionService.GetEntityDefinition(runtime.DefinitionID.ToString());
            if (entityDefinition == null)
                return;

            // Match the runtime component to its definition component.
            var characteristicDefinition = entityDefinition.Components?.OfType<CharacteristicDefinitionDTO>().FirstOrDefault();
            if (characteristicDefinition == null)
                return;

            // Collect current runtime values.
            var currentValues = new Dictionary<AttributeType, float>();
            if (characteristic.Cores != null)
            {
                foreach (var attribute in characteristic.Cores)
                    currentValues[attribute.AttributeType] = attribute.Value;
            }

            if (characteristic.Vitals != null)
            {
                foreach (var attribute in characteristic.Vitals)
                    currentValues[attribute.AttributeType] = attribute.Value;
            }

            // Update existing characteristic text bindings.
            foreach (var (type, value) in currentValues)
            {
                if (bindingMap.TryGetValue(type, out var text))
                    text.text = value.ToString("0.##");
            }

            // Read maximum values from the definition.
            var maxValues = characteristicDefinition.AttributeValues?
                .GroupBy(x => x.Type)
                .ToDictionary(g => g.Key, g => g.First().Max) ?? new Dictionary<AttributeType, float>();

            // Update health and energy.
            UpdateBar(AttributeType.Health, currentValues, maxValues, healthBar, healthText, healthDeltaAnchor);
            UpdateBar(AttributeType.Energy, currentValues, maxValues, energyBar, energyText, energyDeltaAnchor);
            UpdateExperience(characteristic);
        }

        private void EffectSync()
        {
            if (effectContent == null || effectPrefab == null || effectCatalog == null)
                return;

            foreach (Transform child in effectContent)
                Destroy(child.gameObject);
            effectTimers.Clear();

            var effectContainer = playerService?.Runtime?.Components?.OfType<EffectContainerInstanceDTO>().FirstOrDefault();
            if (effectContainer?.TrackingEffects == null)
                return;

            foreach (var effect in effectContainer.TrackingEffects)
            {
                // Effects without an icon in the catalog are not shown
                if (effect == null || !effectCatalog.TryGet(effect.DefinitionID, out var icon))
                    continue;

                var entry = Instantiate(effectPrefab, effectContent);
                entry.sprite = icon;

                // Optional timer text inside the entry prefab; permanent effects (no remaining time) show none
                var timerText = entry.GetComponentInChildren<TMP_Text>(true);
                if (timerText == null)
                    continue;

                bool timed = effect.RemainingTime.HasValue;
                timerText.gameObject.SetActive(timed);
                if (!timed)
                    continue;

                timerText.text = FormatRemaining(effect.RemainingTime.Value);
                effectTimers.Add((timerText, effect.RemainingTime.Value));
            }
        }

        private void UpdateBar(
            AttributeType type,
            Dictionary<AttributeType, float> currentValues,
            Dictionary<AttributeType, float> maxValues,
            Image bar,
            TMP_Text valueText,
            RectTransform deltaAnchor)
        {
            if (bar == null)
                return;

            float current = currentValues.TryGetValue(type, out var value) ? value : 0f;
            ShowDelta(type, current, deltaAnchor);

            float max = maxValues.TryGetValue(type, out var maximum) ? maximum : 0f;
            bar.fillAmount = max > 0f ? Mathf.Clamp01(current / max) : 0f;

            if (valueText != null)
                valueText.text = $"{current:0.##} / {max:0.##}";
        }

        private void UpdateExperience(
            CharacteristicInstanceDTO characteristic)
        {
            // The fraction of Experience is the progress to the next level
            float progress = Mathf.Clamp01(characteristic.Experience - characteristic.CurrentLevel);

            if (experienceBar != null)
                experienceBar.fillAmount = progress;

            if (experienceText == null)
                return;

            // Same formula as the server's CharacteristicInstance.ExperienceToNextLevel
            float max = Constraint.EXPERIENCE_BASE * Mathf.Pow(characteristic.CurrentLevel, Constraint.EXPERIENCE_EXPONENT);
            experienceText.text = $"{Mathf.FloorToInt(progress * max + 0.01f)} / {Mathf.CeilToInt(max)}";
        }

        private static string FormatRemaining(
            float seconds)
        {
            // Tenths under 10s so short effects visibly tick, whole seconds above
            return seconds < 10f ? $"{seconds:0.0}s" : $"{Mathf.CeilToInt(seconds)}s";
        }

        private void ShowDelta(
            AttributeType type,
            float current,
            RectTransform anchor)
        {
            // The first value seen is the baseline, not a change
            bool hadPrevious = lastBarValues.TryGetValue(type, out var previous);
            lastBarValues[type] = current;

            // Hidden HUD would stack frozen numbers until shown again
            if (!hadPrevious || deltaPrefab == null || anchor == null || !anchor.gameObject.activeInHierarchy)
                return;

            float delta = current - previous;
            if (Mathf.Abs(delta) < 0.01f)
                return;

            Instantiate(deltaPrefab, anchor).Play(delta);
        }
        #endregion
    }
}