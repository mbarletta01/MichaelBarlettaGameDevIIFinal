using GarlicGame.Combat;

namespace GarlicGame.Player
{
    // PlayerWindUpSkill, READY: one bool the HUD and cue views watch. Ready = equipped, unlocked, idle, off
    // cooldown, affordable. The first check after spawning is silent (no cue when a room loads).
    public abstract partial class PlayerWindUpSkill
    {
        private bool? wasReady;

        /// <summary>A press now would start the wind-up (ignoring other actions in the way).</summary>
        public bool IsReady => isActiveAndEnabled && Settings != null && IsEquipped && IsUnlocked &&
                               stage == Stage.Idle && cooldownRemaining <= 0f && CanAffordLaunch;

        /// <summary>IsReady changed (true = just became ready). For views: pulse, glint, sound.</summary>
        public event System.Action<bool> ReadyChanged;

        private void TrackReady()
        {
            bool now = IsReady;
            if (wasReady == null || now == wasReady.Value)
            {
                wasReady = now;
                return;
            }
            wasReady = now;
            SafeEvent.Raise(ReadyChanged, now, this);
        }
    }
}
