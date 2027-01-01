using TMPro;
using UnityEngine;

namespace Assets.Source.UI.Component.Effect
{
    [RequireComponent(typeof(TMP_Text))]
    public class FloatingDeltaText : MonoBehaviour
    {
        #region Attributes
        [Header("Motion")]
        [SerializeField] private float riseDistance = 40f;
        [SerializeField] private float lifetime = 1f;

        [Header("Look")]
        [SerializeField] private Color gainColor = new(0.4f, 1f, 0.4f);
        [SerializeField] private Color lossColor = new(1f, 0.35f, 0.35f);

        private RectTransform rectTransform;
        private TMP_Text text;
        private Vector2 startPosition;
        private Color baseColor;
        private float elapsed;
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void Awake()
        {
            rectTransform = (RectTransform)transform;
            text = GetComponent<TMP_Text>();

            // Decoration, never block clicks
            text.raycastTarget = false;
        }

        public void Play(
            float delta)
        {
            Play(delta > 0f ? $"+{delta:0.##}" : $"{delta:0.##}", delta > 0f ? gainColor : lossColor);
        }

        public void Play(
            string message,
            Color color)
        {
            text.text = message;
            baseColor = color;
            text.color = baseColor;
            startPosition = rectTransform.anchoredPosition;
            elapsed = 0f;
        }

        private void Update()
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / lifetime);

            // Ease out: rise fast, then settle while fading
            rectTransform.anchoredPosition = startPosition + Vector2.up * (riseDistance * (1f - (1f - t) * (1f - t)));

            Color color = baseColor;
            color.a = baseColor.a * (1f - t);
            text.color = color;

            if (t >= 1f)
                Destroy(gameObject);
        }
        #endregion
    }
}
