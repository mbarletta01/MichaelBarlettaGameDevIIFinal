using GarlicGame.Data;
using Unity.Cinemachine;
using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>
    /// Shared camera shake via Cinemachine impulse. Caller owns the source; GameCamera adds the listener.
    /// Kicks under ~0.03 tiles (one pixel) are invisible.
    /// </summary>
    public static class CameraShake
    {
        /// <summary>Find or add the impulse source on `owner`; same strength anywhere on screen.</summary>
        public static CinemachineImpulseSource CreateSource(GameObject owner)
        {
            if (!owner.TryGetComponent(out CinemachineImpulseSource source))
                source = owner.AddComponent<CinemachineImpulseSource>();
            if (source.ImpulseDefinition == null) source.ImpulseDefinition = new CinemachineImpulseDefinition();
            // Uniform: same shake regardless of distance.
            source.ImpulseDefinition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
            source.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
            return source;
        }

        /// <summary>Kick the camera `amount` tiles along `direction` (zero = random).</summary>
        /// <param name="directionality">1 = exactly along `direction`; 0 = random.</param>
        /// <param name="duration">Seconds. Overlapping shakes add.</param>
        /// <param name="ignoreTimeScale">Real time: shakes through hitstop / slow motion.</param>
        /// <param name="reason">For the log ("kill", "ricochet hit"). Empty = unnamed.</param>
        public static void Kick(CinemachineImpulseSource source, float amount, Vector2 direction, float directionality,
            float duration, bool ignoreTimeScale, string reason = "")
        {
            float option = Systems.PlayerOptions.ScreenShake; // the player's Screen Shake option (accessibility)
            if (amount > 0f && GameLog.IsOn(LogCategory.Feel))
            {
                string why = string.IsNullOrEmpty(reason) ? "" : $" ({reason})";
                string scaled = option != 1f ? $" x{option:0.##} option" : "";
                GameLog.Write(LogCategory.Feel, $"Shake{why}: {amount:0.###} tiles{scaled}, {duration:0.##}s");
            }
            amount *= option;
            if (amount <= 0f || source == null) return;

            Vector2 random = Random.insideUnitCircle.normalized;
            Vector2 dir = direction.sqrMagnitude > 0.0001f
                ? Vector2.Lerp(random, direction.normalized, directionality)
                : random;
            if (dir.sqrMagnitude < 0.0001f) dir = random;

            source.ImpulseDefinition.ImpulseDuration = duration; // read live so edits apply in Play mode
            CinemachineImpulseManager.Instance.IgnoreTimeScale = ignoreTimeScale;
            source.GenerateImpulseWithVelocity(dir.normalized * amount);
        }
    }
}
