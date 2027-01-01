using Assets.Source.Core;
using Assets.Source.Service;
using Assets.Source.UI.Component.Effect;
using Contract.DTO.Feature.Game.Response;
using Contract.Enum.MetaDomain.Effect;
using System.Collections.Generic;
using UnityEngine;

namespace Assets.Source.UI.Feature.HUD
{
    [RequireComponent(typeof(Canvas))]
    public class HitTextView : MonoBehaviour
    {
        #region Attributes
        private const float MIN_SHOWN_AMOUNT = 0.05f;
        private const float WORLD_SCALE = 0.02f;

        [SerializeField] private FloatingDeltaText textPrefab;
        [SerializeField] private Vector2 offset = new(0f, 2f);
        [SerializeField] private float randomX = 0.4f;
        [SerializeField] private float criticalScale = 1.5f;
        [SerializeField] private Color blockColor = new(0.75f, 0.75f, 0.75f);
        [SerializeField] private Color lifeStealColor = new(0.4f, 1f, 0.4f);

        private static readonly Dictionary<AttributeType, (string icon, Color color)> elements = new()
        {
            [AttributeType.PhysicalDamage] = ("physical-element", new Color(1f, 1f, 1f)),
            [AttributeType.FireDamage] = ("fire-element", new Color(1f, 0.45f, 0.2f)),
            [AttributeType.IceDamage] = ("ice-element", new Color(0.45f, 0.85f, 1f)),
            [AttributeType.EarthDamage] = ("earth-element", new Color(0.8f, 0.6f, 0.35f)),
            [AttributeType.DarkDamage] = ("dark-element", new Color(0.75f, 0.45f, 1f)),
            [AttributeType.LightDamage] = ("light-element", new Color(1f, 0.92f, 0.45f)),
        };

        private EntityService entityService;
        private LocalizeService localizeService;
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void Awake()
        {
            entityService = ServiceProvider.Get<EntityService>();
            localizeService = ServiceProvider.Get<LocalizeService>();

            entityService.OnVitalChanged += ShowHit;

            // Same scale and layer as the entity names, one step above them
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingLayerName = "NameText";
            canvas.sortingOrder = 1;
            transform.localScale = Vector3.one * WORLD_SCALE;
        }

        private void OnDestroy()
        {
            entityService.OnVitalChanged -= ShowHit;
        }

        private void ShowHit(
            EntityVitalChangedDTO dto,
            Vector2 position)
        {
            bool isBlock = dto.VitalChangeReason == VitalChangeReason.Block;
            if (!isBlock && dto.Amount < MIN_SHOWN_AMOUNT)
                return;

            var element = elements[AttributeType.PhysicalDamage];
            if (dto.DamageType.HasValue && elements.TryGetValue(dto.DamageType.Value, out var found))
                element = found;

            string number = dto.Amount.ToString("0.#");
            string damage = $"<sprite name=\"{element.icon}\">{number}";

            switch (dto.VitalChangeReason)
            {
                case VitalChangeReason.Damage:
                    Spawn(damage, element.color, 1f, position);
                    break;

                case VitalChangeReason.Critical:
                    Spawn(string.Format(localizeService.Get("hit-text-view.critical"), damage), element.color, criticalScale, position);
                    break;

                case VitalChangeReason.Block:
                    Spawn(localizeService.Get("hit-text-view.blocked"), blockColor, 1f, position);
                    break;

                case VitalChangeReason.LifeSteal:
                    Spawn($"+{number}", lifeStealColor, 1f, position);
                    break;
            }
        }

        private void Spawn(
            string message,
            Color color,
            float scale,
            Vector2 position)
        {
            var text = Instantiate(textPrefab, transform);
            text.transform.position = position + offset + Vector2.right * Random.Range(-randomX, randomX);
            text.transform.localScale *= scale;
            text.Play(message, color);
        }
        #endregion
    }
}
