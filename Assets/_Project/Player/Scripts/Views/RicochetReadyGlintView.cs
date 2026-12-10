using System.Text;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Systems;
using UnityEngine;

namespace GarlicGame.Player
{
    /// <summary>
    /// A brief glint on the garlic when ricochet becomes ready (RicochetReadyCueConfig): on / off, Reduce Flashing,
    /// a quiet time between glints. Uses the sprite's flash channel and gives way to a hit flash. View only.
    /// </summary>
    public class RicochetReadyGlintView : MonoBehaviour, IDebugInfo
    {
        [SerializeField] private RicochetReadyCueConfig config;

        private PlayerRicochetSkill ricochet;
        private SpriteEffects effects;
        private HitFlash hitFlash;
        private float glintStart = -1f;
        private float lastGlint = float.NegativeInfinity;
        private string lastResult = "none yet";

        private void OnValidate() => ConfigAutoAssign.Fill(ref config, this);

        private void Awake()
        {
            ConfigAutoAssign.Fill(ref config, this);
            ricochet = GetComponent<PlayerRicochetSkill>();
            effects = SpriteEffects.On(this);
            hitFlash = GetComponentInChildren<HitFlash>();
        }

        private void OnEnable() { if (ricochet != null) ricochet.ReadyChanged += OnReadyChanged; }

        private void OnDisable()
        {
            if (ricochet != null) ricochet.ReadyChanged -= OnReadyChanged;
            StopGlint();
        }

        private void OnReadyChanged(bool ready)
        {
            if (!ready || config == null) return;
            float strength = Strength;
            float quietLeft = lastGlint + config.GlintQuietSeconds - Time.unscaledTime;
            if (!config.GlintEnabled || strength <= 0f || effects == null || !effects.ShaderReady)
                lastResult = "ready: no glint (off)";
            else if (quietLeft > 0f)
                lastResult = $"ready: no glint (quiet {quietLeft:0.0}s left)";
            else
            {
                glintStart = lastGlint = Time.unscaledTime;
                lastResult = "ready: glint";
            }
            GameLog.Write(LogCategory.Skills, $"Ricochet {lastResult}", this);
        }

        private float Strength => config.GlintStrength * (PlayerOptions.ReduceFlashing ? config.ReducedFlashingScale : 1f);

        // Real time: pauses and slow motion don't stretch it.
        private void Update()
        {
            if (glintStart < 0f) return;
            if (hitFlash != null && hitFlash.IsFlashing) { glintStart = -1f; return; } // a hit's flash wins; it clears the channel
            float t = (Time.unscaledTime - glintStart) / config.GlintSeconds;
            if (t >= 1f) { StopGlint(); return; }
            effects.SetFlash(config.GlintColor, Strength * Mathf.Sin(t * Mathf.PI));
        }

        private void StopGlint()
        {
            if (glintStart < 0f) return;
            glintStart = -1f;
            if (effects != null && (hitFlash == null || !hitFlash.IsFlashing)) effects.SetFlash(config.GlintColor, 0f);
        }

        public string DebugTitle => "Ricochet ready cue";

        public void AppendDebugInfo(StringBuilder into)
        {
            into.Append("ready: ").AppendLine(ricochet != null && ricochet.IsReady ? "yes" : "no");
            into.Append("last: ").AppendLine(lastResult);
            if (config != null)
                into.Append("glint ").Append(config.GlintEnabled ? "on" : "off").Append(", strength ")
                    .Append(Strength.ToString("0.00")).Append(", quiet ").Append(config.GlintQuietSeconds.ToString("0.#")).AppendLine("s");
        }
    }
}
