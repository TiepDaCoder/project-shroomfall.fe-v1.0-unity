using Assets.Source.Data;
using Assets.Source.Utility;
using Contract.Enum.EntityDomain;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Source.UI.Component.Shared
{
    public class EntityPreviewView : MonoBehaviour
    {
        #region Attributes
        [Header("UI Render Target")]
        [SerializeField] private Image image;

        [Header("Hidden World Components")]
        [SerializeField] private SpriteRenderer hiddenRenderer;
        [SerializeField] private Animator previewAnimator;

        private Animator[] layerAnimators;
        private SpriteRenderer[] layerRenderers;
        private Image[] layerImages;
        #endregion

        #region Properties
        #endregion

        #region Methods
        public void Apply(
            EntityAsset entity,
            Color skinColor,
            EntityDirection direction,
            AnimatorOverrideController[] layers = null)
        {
            if (previewAnimator != null && entity != null)
            {
                previewAnimator.runtimeAnimatorController = entity.animatorOverride;

                // Force the action to IDLE
                previewAnimator.SetFloat("Action", (float)EntityAction.IDLE);

                // Translate the direction enum to its Vector2 representation
                Vector2 directionVector = DirectionHelper.DirectionToVector(direction);

                // Set parameters to force the animator into the right state
                previewAnimator.SetFloat("MoveX", directionVector.x);
                previewAnimator.SetFloat("MoveY", directionVector.y);
                previewAnimator.Update(0f);
            }

            // Grab the sprite the animator just evaluated onto the SpriteRenderer
            if (hiddenRenderer != null && image != null)
            {
                image.sprite = hiddenRenderer.sprite;
                image.color = skinColor;
            }

            ApplyLayers(layers, direction);
        }

        private void ApplyLayers(
            AnimatorOverrideController[] layers,
            EntityDirection direction)
        {
            bool anyLayer = layers != null && System.Array.Exists(layers, c => c != null);
            if (layerAnimators == null && !anyLayer)
                return;

            EnsureLayers();
            Vector2 directionVector = DirectionHelper.DirectionToVector(direction);

            for (int i = 0; i < layerAnimators.Length; i++)
            {
                var controller = layers != null && i < layers.Length ? layers[i] : null;
                layerImages[i].enabled = controller != null;
                if (controller == null)
                    continue;

                var animator = layerAnimators[i];
                animator.runtimeAnimatorController = controller;
                animator.SetFloat("Action", (float)EntityAction.IDLE);
                animator.SetFloat("MoveX", directionVector.x);
                animator.SetFloat("MoveY", directionVector.y);
                animator.Update(0f);

                layerImages[i].sprite = layerRenderers[i].sprite;
            }
        }

        private void EnsureLayers()
        {
            if (layerAnimators != null)
                return;

            int count = AppearanceLayerCatalogSO.LayerCount;
            layerAnimators = new Animator[count];
            layerRenderers = new SpriteRenderer[count];
            layerImages = new Image[count];

            for (int i = 0; i < count; i++)
            {
                var hidden = new GameObject($"PreviewLayer-{i}");
                hidden.transform.SetParent(hiddenRenderer.transform, false);
                layerRenderers[i] = hidden.AddComponent<SpriteRenderer>();
                layerRenderers[i].enabled = false;
                layerAnimators[i] = hidden.AddComponent<Animator>();

                // Same rect as the skin image, drawn just above the previous layer
                var layerImage = Instantiate(image, image.transform.parent);
                layerImage.name = $"{image.name}-Layer-{i}";
                layerImage.color = Color.white;
                layerImage.raycastTarget = false;
                layerImage.transform.SetSiblingIndex(image.transform.GetSiblingIndex() + 1 + i);
                layerImage.enabled = false;
                layerImages[i] = layerImage;
            }
        }
        #endregion
    }
}