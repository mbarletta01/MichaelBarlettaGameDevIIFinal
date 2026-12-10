using GarlicGame.Combat;
using UnityEngine;

namespace GarlicGame.Enemies
{
    // SplitterEnemy, the slam's ground warning. Announced here, drawn by GroundWarningsView.
    public partial class SplitterEnemy : IGroundWarning
    {
        private bool warningShown;

        public GroundWarningKind Kind => GroundWarningKind.Crusher;
        public Vector2 Center => transform.position;
        public float Radius => config != null ? config.SlamRadius : 0f;
        public float Progress => config != null ? Mathf.Clamp01(phaseTime / config.Windup) : 0f;
        public float TimeLeft => config != null ? Mathf.Max(0f, config.Windup - phaseTime) : 0f;
        public bool Locked => true;
        public float FallHeight => -1f; // nothing falling: no shadow

        private void StartWarning()
        {
            if (warningShown) return;
            warningShown = true;
            GroundWarnings.Announce(this);
        }

        private void EndWarning(bool impact)
        {
            if (!warningShown) return;
            warningShown = false;
            GroundWarnings.End(this, impact);
        }
    }
}
