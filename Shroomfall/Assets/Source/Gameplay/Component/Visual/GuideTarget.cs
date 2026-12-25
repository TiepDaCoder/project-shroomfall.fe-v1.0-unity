using Contract.Enum.EntityDomain;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Assets.Source.Gameplay.Component.Visual
{
    public class GuideTarget : MonoBehaviour
    {
        #region Attributes
        [SerializeField] private TutorialStep[] steps = Array.Empty<TutorialStep>();

        private static readonly List<GuideTarget> activeTargets = new();
        #endregion

        #region Properties
        #endregion

        #region Methods
        private void OnEnable()
        {
            activeTargets.Add(this);
        }

        private void OnDisable()
        {
            activeTargets.Remove(this);
        }

        public static GuideTarget FindNearest(
            TutorialStep step,
            Vector2 position)
        {
            GuideTarget nearest = null;
            float nearestDistance = float.MaxValue;

            foreach (GuideTarget target in activeTargets)
            {
                if (Array.IndexOf(target.steps, step) < 0)
                    continue;

                float distance = ((Vector2)target.transform.position - position).sqrMagnitude;
                if (distance >= nearestDistance)
                    continue;

                nearest = target;
                nearestDistance = distance;
            }

            return nearest;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, 0.5f);
        }
        #endregion
    }
}
