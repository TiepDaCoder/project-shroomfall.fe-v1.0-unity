using Assets.Source.Data;
using Assets.Source.Enum;
using Assets.Source.Utility;
using Contract;
using Contract.Enum.EntityDomain;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Assets.Source.Gameplay.Component.Visual
{
    public class VisualView : MonoBehaviour
    {
        #region Attributes
        [Header("Renderers")]
        [SerializeField] private SpriteRenderer skinRenderer;
        [SerializeField] private SpriteRenderer itemRenderer;

        [Header("Animators")]
        [SerializeField] private Animator skinAnimator;
        [SerializeField] private Animator itemAnimator;

        [SerializeField] private TMP_Text nameText;

        [Header("Retro Flash Durations")]
        [Tooltip("Time spent solid White")][SerializeField] private float whiteStageDuration = 0.05f;
        [Tooltip("Time spent solid Red")][SerializeField] private float redStageDuration = 0.05f;
        [Tooltip("Time spent solid Black")][SerializeField] private float blackStageDuration = 0.05f;

        private const float WINDUP_FLASH_SPEED = 4f;
        private const float WINDUP_FLASH_AMOUNT = 0.7f;
        private const float SERVER_ECHO_SECONDS = 1f; // longest delay after which the server's copy of a predicted attack is still skipped

        private Coroutine damageRoutine;

        private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
        private static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");

        private MaterialPropertyBlock skinBlock;
        private MaterialPropertyBlock itemBlock;

        private SpriteRenderer[] layerRenderers;
        private Animator[] layerAnimators;

        private EntityAction currentAction = EntityAction.IDLE;
        private EntityDirection currentDirection = EntityDirection.DOWN;

        private bool isPredicting;
        private float predictedEnd;
        private float echoEnd;
        private EntityAction actionAfterPrediction;
        #endregion

        #region Properties
        public bool IsAttacking => IsAttack(currentAction);
        #endregion

        #region Methods
        private void Awake()
        {
            skinBlock = new MaterialPropertyBlock();
            itemBlock = new MaterialPropertyBlock();
        }

        private void Update()
        {
            if (!isPredicting || Time.time < predictedEnd)
                return;

            isPredicting = false;
            if (IsAttacking)
                SetAction(actionAfterPrediction);
        }

        private void LateUpdate()
        {
            if (layerAnimators == null || skinAnimator == null || skinAnimator.runtimeAnimatorController == null)
                return;

            var skin = skinAnimator.GetCurrentAnimatorStateInfo(0);
            float action = skinAnimator.GetFloat("Action");
            float moveX = skinAnimator.GetFloat("MoveX");
            float moveY = skinAnimator.GetFloat("MoveY");

            foreach (var animator in layerAnimators)
            {
                if (animator.runtimeAnimatorController == null)
                    continue;

                var layer = animator.GetCurrentAnimatorStateInfo(0);
                bool inSync = layer.fullPathHash == skin.fullPathHash
                    && Mathf.Abs(layer.normalizedTime - skin.normalizedTime) < 0.01f
                    && animator.GetFloat("Action") == action
                    && animator.GetFloat("MoveX") == moveX
                    && animator.GetFloat("MoveY") == moveY;
                if (inSync)
                    continue;

                animator.SetFloat("Action", action);
                animator.SetFloat("MoveX", moveX);
                animator.SetFloat("MoveY", moveY);
                animator.Play(skin.fullPathHash, 0, skin.normalizedTime);
                animator.Update(0f);
            }
        }

        public void ApplyAppearance(
            EntityAsset entity,
            Color skinColor,
            string name)
        {
            if (entity != null && skinAnimator != null && skinAnimator.runtimeAnimatorController != entity.animatorOverride)
            {
                // A new controller starts from default parameters: restore the current pose
                skinAnimator.runtimeAnimatorController = entity.animatorOverride;
                SetAnimatorAction(skinAnimator, currentAction);
                SetAnimatorDirection(skinAnimator, DirectionHelper.DirectionToVector(currentDirection));
            }

            if (skinRenderer != null)
                skinRenderer.color = skinColor;

            if (name != null)
                SetName(name);
        }

        public void ApplyLayers(
            AnimatorOverrideController[] controllers)
        {
            bool anyLayer = controllers != null && System.Array.Exists(controllers, c => c != null);
            if (layerAnimators == null && !anyLayer)
                return;

            EnsureLayers();

            for (int i = 0; i < layerAnimators.Length; i++)
            {
                var controller = controllers != null && i < controllers.Length ? controllers[i] : null;
                var animator = layerAnimators[i];

                animator.runtimeAnimatorController = controller;
                layerRenderers[i].enabled = controller != null;
                if (controller == null)
                    continue;

                // A new controller starts from its defaults, so copy the skin's state to stay frame-aligned
                SetAnimatorAction(animator, currentAction);
                SetAnimatorDirection(animator, DirectionHelper.DirectionToVector(currentDirection));
                if (skinAnimator != null && skinAnimator.runtimeAnimatorController != null)
                {
                    var state = skinAnimator.GetCurrentAnimatorStateInfo(0);
                    if (animator.HasState(0, state.fullPathHash))
                        animator.Play(state.fullPathHash, 0, state.normalizedTime);
                }
            }
        }

        private void EnsureLayers()
        {
            if (layerAnimators != null)
                return;

            int count = AppearanceLayerCatalogSO.LayerCount;
            layerRenderers = new SpriteRenderer[count];
            layerAnimators = new Animator[count];

            for (int i = 0; i < count; i++)
            {
                var layerObject = new GameObject($"Layer-{(AppearanceLayer)i}");
                layerObject.transform.SetParent(skinRenderer.transform, false);

                var renderer = layerObject.AddComponent<SpriteRenderer>();
                renderer.sharedMaterial = skinRenderer.sharedMaterial;
                renderer.sortingLayerID = skinRenderer.sortingLayerID;
                renderer.sortingOrder = skinRenderer.sortingOrder + 1 + i;
                renderer.flipX = skinRenderer.flipX;
                renderer.enabled = false;

                layerRenderers[i] = renderer;
                layerAnimators[i] = layerObject.AddComponent<Animator>();
            }

            // The held item stays above every layer
            if (itemRenderer != null && itemRenderer.sortingOrder <= skinRenderer.sortingOrder + count)
                itemRenderer.sortingOrder = skinRenderer.sortingOrder + count + 1;
        }

        // Shows one picture instead of the animation; null goes back to the animation
        public void SetStillSprite(
            Sprite sprite)
        {
            bool isStill = sprite != null;
            if (isStill)
                skinRenderer.sprite = sprite;

            if (skinAnimator.enabled != isStill)
                return;

            skinAnimator.enabled = !isStill;
            if (isStill)
                return;

            // An animator forgets its parameters while it is disabled
            SetAnimatorAction(skinAnimator, currentAction);
            SetAnimatorDirection(skinAnimator, DirectionHelper.DirectionToVector(currentDirection));
        }

        public bool Contains(
            Vector2 worldPosition)
        {
            Bounds bounds = skinRenderer.bounds;
            return bounds.Contains(new Vector3(worldPosition.x, worldPosition.y, bounds.center.z));
        }

        public void SetName(
            string name)
        {
            if (nameText != null)
                nameText.text = name;
        }

        public void HoldItem(
            ItemAsset item)
        {
            var controller = item != null ? item.animatorOverride : null;
            if (itemAnimator == null || itemAnimator.runtimeAnimatorController == controller)
                return;

            // A new controller starts from default parameters: restore the current pose
            itemAnimator.runtimeAnimatorController = controller;
            SetAnimatorAction(itemAnimator, currentAction);
            SetAnimatorDirection(itemAnimator, DirectionHelper.DirectionToVector(currentDirection));
        }

        // Plays the local player's attack before the server confirms it, for as long as the server will
        public void PredictAction(
            EntityAction action)
        {
            if (!IsAttack(action))
                return;

            if (!isPredicting)
                actionAfterPrediction = IsAttacking ? EntityAction.IDLE : currentAction;

            isPredicting = true;
            predictedEnd = Time.time + Constraint.LOCK_ACTION_DURATION;
            echoEnd = Time.time + SERVER_ECHO_SECONDS;
            SetAction(action);
        }

        public void SetServerAction(
            EntityAction action)
        {
            // The server's copy of an attack that already played here
            if (IsAttack(action) && Time.time < echoEnd)
                return;

            // Sent before the server knew about the attack: must not cut it short
            if (isPredicting && action is (EntityAction.IDLE or EntityAction.RUN))
            {
                actionAfterPrediction = action;
                return;
            }

            SetAction(action);
        }

        private static bool IsAttack(
            EntityAction action)
        {
            return action is EntityAction.SWING or EntityAction.SHOOT or EntityAction.CAST;
        }

        public void SetAction(
            EntityAction action)
        {
            if (action == EntityAction.DAMAGED)
            {
                if (damageRoutine != null)
                    StopCoroutine(damageRoutine);

                damageRoutine = StartCoroutine(DamageFlashSequence());
                return;
            }

            if (currentAction == action)
                return;
            currentAction = action;

            SetAnimatorAction(skinAnimator, action);
            SetAnimatorAction(itemAnimator, action);
            if (layerAnimators != null)
                foreach (var animator in layerAnimators)
                    SetAnimatorAction(animator, action);

            if (action == EntityAction.WINDUP)
                StartCoroutine(WindupFlashSequence());
        }

        public float PlayDead()
        {
            var clip = FindDeadClip();
            if (clip == null)
                return 0f;

            SetAction(EntityAction.DEAD);

            // Every action shares one state whose time keeps running, so a non-looping clip would start on its last frame
            skinAnimator.Play(skinAnimator.GetCurrentAnimatorStateInfo(0).fullPathHash, 0, 0f);
            return clip.length;
        }

        private AnimationClip FindDeadClip()
        {
            if (skinAnimator == null || skinAnimator.runtimeAnimatorController is not AnimatorOverrideController controller)
                return null;

            string clipName = $"dead-{currentDirection.ToString().ToLowerInvariant()}";
            var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>(controller.overridesCount);
            controller.GetOverrides(overrides);

            return overrides.Find(pair => pair.Key != null && pair.Key.name == clipName).Value;
        }

        public void SetDirection(
            EntityDirection direction)
        {
            if (currentDirection == direction)
                return;

            currentDirection = direction;
            Vector2 value = DirectionHelper.DirectionToVector(direction);
            SetAnimatorDirection(skinAnimator, value);
            SetAnimatorDirection(itemAnimator, value);
            if (layerAnimators != null)
                foreach (var animator in layerAnimators)
                    SetAnimatorDirection(animator, value);
        }

        private void SetAnimatorAction(
            Animator animator,
            EntityAction action)
        {
            if (animator == null || animator.runtimeAnimatorController == null)
                return;

            // A windup has no animation of its own, it flashes the idle one
            int actionInt = (int)(action == EntityAction.WINDUP ? EntityAction.IDLE : action);

            animator.SetFloat("Action", actionInt);
        }

        private void SetAnimatorDirection(
            Animator animator,
            Vector2 direction)
        {
            if (animator == null || animator.runtimeAnimatorController == null)
                return;

            animator.SetFloat("MoveX", direction.x);
            animator.SetFloat("MoveY", direction.y);
        }

        private IEnumerator DamageFlashSequence()
        {
            // 1. STAGE WHITE (Full Intensity)
            SetFlash(skinRenderer, skinBlock, 1f, Color.white);
            SetFlash(itemRenderer, itemBlock, 1f, Color.white);
            SetLayerFlash(1f, Color.white);
            yield return new WaitForSeconds(whiteStageDuration);

            // 2. STAGE RED
            SetFlash(skinRenderer, skinBlock, 1f, Color.red);
            SetFlash(itemRenderer, itemBlock, 1f, Color.red);
            SetLayerFlash(1f, Color.red);
            yield return new WaitForSeconds(redStageDuration);

            // 3. STAGE BLACK
            SetFlash(skinRenderer, skinBlock, 1f, Color.black);
            SetFlash(itemRenderer, itemBlock, 1f, Color.black);
            SetLayerFlash(1f, Color.black);
            yield return new WaitForSeconds(blackStageDuration);

            // 4. RETURN TO NORMAL (Clear Flash Effect)
            SetFlash(skinRenderer, skinBlock, 0f, Color.clear);
            SetFlash(itemRenderer, itemBlock, 0f, Color.clear);
            SetLayerFlash(0f, Color.clear);

            damageRoutine = null;
        }

        private IEnumerator WindupFlashSequence()
        {
            float elapsed = 0f;
            while (currentAction == EntityAction.WINDUP)
            {
                // A damage flash in progress goes first
                if (damageRoutine == null)
                {
                    float amount = Mathf.PingPong(elapsed * WINDUP_FLASH_SPEED, WINDUP_FLASH_AMOUNT);
                    SetFlash(skinRenderer, skinBlock, amount, Color.red);
                    SetLayerFlash(amount, Color.red);
                }

                elapsed += Time.deltaTime;
                yield return null;
            }

            if (damageRoutine == null)
            {
                SetFlash(skinRenderer, skinBlock, 0f, Color.clear);
                SetLayerFlash(0f, Color.clear);
            }
        }

        private void SetLayerFlash(
            float amount,
            Color flashColor)
        {
            if (layerRenderers == null)
                return;

            // SetPropertyBlock copies the values, so one block serves every layer
            foreach (var renderer in layerRenderers)
                SetFlash(renderer, itemBlock, amount, flashColor);
        }

        private void SetFlash(
            SpriteRenderer renderer,
            MaterialPropertyBlock block,
            float amount,
            Color flashColor)
        {
            if (renderer == null)
                return;

            renderer.GetPropertyBlock(block);

            block.SetFloat(FlashAmountId, amount);
            block.SetColor(FlashColorId, flashColor);

            renderer.SetPropertyBlock(block);
        }
        #endregion
    }
}