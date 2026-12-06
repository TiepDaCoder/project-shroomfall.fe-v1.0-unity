using UnityEngine;
using UnityEngine.Rendering;

namespace Assets.Source.Gameplay.Component.Visual
{
    [ExecuteAlways]
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(SortingGroup))]
    public class YSortView : MonoBehaviour
    {
        #region Attributes
        [SerializeField] private int layer;
        private SortingGroup group;
        private SpriteRenderer spriteRenderer;
        private const float SORT_STEP = 0.5f;
        private const int SORT_MULTIPLIER = 10;
        private const int LAYER_MULTIPLIER = 10000;
        #endregion

        #region Unity Lifecycle
        private void OnEnable()
        {
            group = GetComponent<SortingGroup>();
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void LateUpdate()
        {
            if (group == null || spriteRenderer == null)
                return;

            float bottomY = spriteRenderer.bounds.min.y;

            // Round to nearest 0.5 unit
            float snappedBottomY = Mathf.Round(bottomY / SORT_STEP) * SORT_STEP;

            group.sortingOrder = layer * LAYER_MULTIPLIER + Mathf.RoundToInt(-snappedBottomY * SORT_MULTIPLIER);
        }
        #endregion
    }
}