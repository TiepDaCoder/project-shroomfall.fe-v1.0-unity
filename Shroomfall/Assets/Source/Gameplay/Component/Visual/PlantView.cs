using Contract.DTO.Runtime.EntityDomain.Component;
using System;
using UnityEngine;

namespace Assets.Source.Gameplay.Component.Visual
{
    // Shows the picture of the current growing phase, and the time left when asked
    public class PlantView : MonoBehaviour
    {
        #region Attributes
        private const float TIME_SHOWN_SECONDS = 2f;

        private VisualView visualView;
        private Sprite[] phases;
        private float growSeconds;
        private float ripeAt;
        private float hideTimeAt;
        private bool isTimeShown;
        private bool isGrown;
        #endregion

        #region Properties
        public bool IsRipe => RemainingSeconds <= 0f;
        private float RemainingSeconds => Mathf.Max(0f, ripeAt - Time.realtimeSinceStartup);
        #endregion

        #region Methods
        public void Initialize(
            PlantInstanceDTO plant,
            Sprite[] phases,
            VisualView visualView)
        {
            this.visualView = visualView;
            this.phases = phases;
            growSeconds = plant.GrowSeconds;
            ripeAt = Time.realtimeSinceStartup + plant.RemainingSeconds;
            Refresh();
        }

        public void ShowRemainingTime()
        {
            isTimeShown = true;
            hideTimeAt = Time.realtimeSinceStartup + TIME_SHOWN_SECONDS;
        }

        private void Update()
        {
            if (!isGrown)
                Refresh();

            if (!isTimeShown)
                return;

            isTimeShown = !IsRipe && Time.realtimeSinceStartup < hideTimeAt;
            visualView.SetName(isTimeShown ? FormatRemaining() : string.Empty);
        }

        private void Refresh()
        {
            isGrown = IsRipe;
            if (isGrown || phases == null || phases.Length == 0)
            {
                visualView.SetStillSprite(null);
                return;
            }

            int phase = (int)((1f - RemainingSeconds / growSeconds) * phases.Length);
            visualView.SetStillSprite(phases[Mathf.Clamp(phase, 0, phases.Length - 1)]);
        }

        private string FormatRemaining()
        {
            var time = TimeSpan.FromSeconds(Mathf.CeilToInt(RemainingSeconds));
            return $"{(int)time.TotalHours:00}:{time.Minutes:00}:{time.Seconds:00}";
        }
        #endregion
    }
}
