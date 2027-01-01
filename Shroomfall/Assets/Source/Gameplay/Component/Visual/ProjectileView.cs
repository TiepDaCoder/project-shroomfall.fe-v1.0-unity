using Contract.DTO.Runtime.EntityDomain.Component;
using UnityEngine;

namespace Assets.Source.Gameplay.Component.Visual
{
    // Moves straight projectiles (the server sends no positions for them), turns homing ones and draws lasers
    public class ProjectileView : MonoBehaviour
    {
        #region Attributes
        private const float WARNING_WIDTH = 0.15f;
        private const float WARNING_ALPHA = 0.5f;

        private ProjectileInstanceDTO projectile;
        private Vector3 velocity;
        private Vector3 lastPosition;
        private Vector3 beamStart;
        private Color beamColor;
        private LineRenderer beam;
        private float age;
        #endregion

        #region Properties
        #endregion

        #region Methods
        public void Initialize(
            ProjectileInstanceDTO projectile,
            CollisionInstanceDTO collision,
            Color color)
        {
            this.projectile = projectile;
            lastPosition = transform.position;

            if (projectile.BeamConfig != null)
            {
                // The line is a child of the rotated entity, so it always runs along the local x axis
                beamStart = collision != null ? new Vector3(collision.CollisionOffset.X, collision.CollisionOffset.Y, 0f) : Vector3.zero;
                beamColor = color;
                CreateBeam();
                SetBeamReach(projectile.BeamReach);
            }
            else if (projectile.TurnRate <= 0f)
            {
                velocity = new Vector3(projectile.Direction.X, projectile.Direction.Y, 0f) * projectile.Velocity;
            }
        }

        public void SetBeamReach(
            float reach)
        {
            if (beam != null)
                beam.SetPosition(1, beamStart + Vector3.right * reach);
        }

        private void Update()
        {
            if (projectile == null)
                return;

            transform.position += velocity * Time.deltaTime;

            if (beam != null)
            {
                age += Time.deltaTime;
                DrawBeam(age >= projectile.BeamConfig.WarmupSeconds);
            }
        }

        private void LateUpdate()
        {
            if (projectile == null || projectile.TurnRate <= 0f)
                return;

            Vector3 move = transform.position - lastPosition;
            lastPosition = transform.position;
            if (move.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(move.y, move.x) * Mathf.Rad2Deg);
        }

        private void CreateBeam()
        {
            beam = gameObject.AddComponent<LineRenderer>();
            beam.useWorldSpace = false;
            beam.positionCount = 2;
            beam.numCapVertices = 4;
            beam.sortingOrder = short.MaxValue; // above every entity it crosses
            beam.SetPosition(0, beamStart);

            var sprite = GetComponentInChildren<SpriteRenderer>();
            if (sprite != null)
            {
                beam.sharedMaterial = sprite.sharedMaterial;
                beam.sortingLayerID = sprite.sortingLayerID;
            }

            DrawBeam(isActive: false);
        }

        private void DrawBeam(
            bool isActive)
        {
            float width = projectile.BeamConfig.Width;
            beam.widthMultiplier = isActive ? width : width * WARNING_WIDTH;

            var color = beamColor;
            color.a = isActive ? 1f : WARNING_ALPHA;
            beam.startColor = color;
            beam.endColor = color;
        }
        #endregion
    }
}
