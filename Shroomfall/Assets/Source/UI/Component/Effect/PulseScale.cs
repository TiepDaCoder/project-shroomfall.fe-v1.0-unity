using UnityEngine;

namespace Assets.Source.UI.Component.Effect
{
    public class PulseScale : MonoBehaviour
    {
        #region Attributes
        [Header("Pulse")]
        [SerializeField] private float minScale = 0.9f;
        [SerializeField] private float maxScale = 1.15f;
        [Tooltip("Seconds for one full small → big → small cycle.")]
        [SerializeField] private float period = 1f;

        private Vector3 originalScale;
        private float elapsed;
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void Awake()
        {
            originalScale = transform.localScale;
        }

        private void OnEnable()
        {
            // Every time it shows (e.g. a new unread dot), start from the small end
            elapsed = 0f;
            transform.localScale = originalScale * minScale;
        }

        private void Update()
        {
            if (period <= 0f)
                return;

            // Unscaled, so it keeps pulsing while the game is paused
            elapsed += Time.unscaledDeltaTime;

            // Cosine eases in and out at both ends: 0 → 1 → 0 over one period
            float t = 0.5f - 0.5f * Mathf.Cos(elapsed / period * Mathf.PI * 2f);
            transform.localScale = originalScale * Mathf.Lerp(minScale, maxScale, t);
        }

        private void OnDisable()
        {
            transform.localScale = originalScale;
        }
        #endregion
    }
}