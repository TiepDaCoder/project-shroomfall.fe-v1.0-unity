using Assets.Source.Core;
using Assets.Source.Service;
using Contract.Enum.EntityDomain;
using UnityEngine;

namespace Assets.Source.Gameplay.Component.Visual
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class GuideArrow : MonoBehaviour
    {
        #region Attributes
        [Tooltip("Point the arrow circles around, relative to the player")]
        [SerializeField] private Vector2 centerOffset;
        [SerializeField] private float distanceFromPlayer = 1.5f;
        [Tooltip("Hidden once the player is this close to the target")]
        [SerializeField] private float hideDistance = 2f;

        private SpriteRenderer spriteRenderer;
        private TutorialService tutorialService;
        private UIService uiService;

        private TutorialStep step;
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            tutorialService = ServiceProvider.Get<TutorialService>();
            uiService = ServiceProvider.Get<UIService>();

            // Services
            tutorialService.OnStepChanged += Refresh;

            Refresh();
        }

        private void OnDestroy()
        {
            // Services
            tutorialService.OnStepChanged -= Refresh;
        }

        private void LateUpdate()
        {
            Vector2 center = (Vector2)transform.parent.position + centerOffset;
            GuideTarget target = IsBlocked() ? null : GuideTarget.FindNearest(step, center);
            Vector2 direction = target == null ? Vector2.zero : (Vector2)target.transform.position - center;

            spriteRenderer.enabled = target != null && direction.magnitude > hideDistance;
            if (!spriteRenderer.enabled)
                return;

            transform.SetPositionAndRotation(
                center + direction.normalized * distanceFromPlayer,
                Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg));
        }

        private void Refresh()
        {
            step = tutorialService.Step;
        }

        private bool IsBlocked()
        {
            return uiService.IsTransitioning || uiService.IsDialogueOpen || uiService.IsBackpackOpen || uiService.IsMapOpen;
        }
        #endregion
    }
}
