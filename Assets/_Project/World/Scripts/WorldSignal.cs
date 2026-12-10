using System;
using System.Collections.Generic;
using System.Text;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>
    /// Anything on / off in the world (switch, group, gate = open, encounter = cleared). Reactors list signals.
    /// Shared base:
    ///   - one place to change state: logs (World) and raises Changed
    ///   - Remember: stored in GameSession under WorldId, restored before any Start
    ///   - live state in F1 when near
    ///   - hits that don't count (wrong weapon / element): logged, and HitRejected for views to say "no"
    /// </summary>
    [RequireComponent(typeof(WorldId))]
    public abstract class WorldSignal : MonoBehaviour, IDebugInfo
    {
        private static readonly List<WorldSignal> Registered = new List<WorldSignal>();

        /// <summary>Every enabled signal (F1 lists nearby ones).</summary>
        public static IReadOnlyList<WorldSignal> All => Registered;

        [Tooltip("Remember state across visits and in the save.")]
        [SerializeField] private bool remember = true;

        private WorldId worldId;

        public bool IsOn { get; private set; }

        /// <summary>Last change was unseen (restore, scene start): views snap.</summary>
        public bool LastChangeWasInstant { get; private set; }

        /// <summary>Turned on / off.</summary>
        public event Action<WorldSignal> Changed;

        /// <summary>A player's hit didn't count (wrong weapon or element). Views puff and play a sound.</summary>
        public event Action<WorldSignal> HitRejected;

        public virtual string DebugTitle => name;

        /// <summary>Some kinds can't be remembered (timed switches).</summary>
        protected virtual bool CanBeRemembered => true;

        private bool Remembers => remember && CanBeRemembered && worldId != null && worldId.HasId;

        protected virtual void Awake()
        {
            worldId = GetComponent<WorldId>();
            // Restored in Awake, before others' Start.
            if (Remembers && worldId.Load() == 1)
            {
                IsOn = true;
                LastChangeWasInstant = true;
                OnRestored(true);
                GameLog.Write(LogCategory.World, $"{name} restored ON (remembered from earlier)", this);
            }
        }

        protected virtual void OnEnable()
        {
            Registered.Add(this);
            WorldDebugList.Join(this);
        }

        protected virtual void OnDisable()
        {
            Registered.Remove(this);
            WorldDebugList.Leave(this);
        }

        /// <summary>Restored: subclasses match it silently.</summary>
        protected virtual void OnRestored(bool on) { }

        /// <summary>The one way a signal changes. `reason` for the log; `instant` = views snap.</summary>
        protected void SetOn(bool on, string reason, bool instant = false)
        {
            if (on == IsOn) return;
            IsOn = on;
            LastChangeWasInstant = instant;
            if (Remembers) worldId.Save(on ? 1 : 0);
            GameLog.Write(LogCategory.World, $"{name} {(on ? OnWord : OffWord)}{(string.IsNullOrEmpty(reason) ? "" : $" ({reason})")}", this);
            SafeEvent.Raise(Changed, this, this);
        }

        /// <summary>A hit didn't count: log why; a player's own hit (not a status tick) also tells views.</summary>
        protected void RejectHit(in HitInfo hit, string attacker, string why)
        {
            GameLog.Write(LogCategory.World, $"{name} ignored a hit from {attacker}: {why}", this);
            if (hit.AttackerTeam != Team.Player || hit.IsDamageOverTime) return;
            SafeEvent.Raise(HitRejected, this, this);
        }

        /// <summary>Log words, e.g. "opened" / "closed".</summary>
        protected virtual string OnWord => "ON";
        protected virtual string OffWord => "OFF";

        public virtual void AppendDebugInfo(StringBuilder into)
        {
            into.Append("state: ").AppendLine(IsOn ? OnWord : OffWord);
            if (remember && CanBeRemembered && (worldId == null || !worldId.HasId))
                into.AppendLine("remember: no WorldId (placed at runtime?), not saved");
        }

        // Reset each Play (domain reload may be off).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Registered.Clear();
    }
}
