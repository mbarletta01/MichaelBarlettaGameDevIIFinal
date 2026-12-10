using System;
using System.Text;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>
    /// On a character: which Surface its feet are on, and the grip that gives. Burning: SurfaceContact.Burning.cs.
    /// Movement code multiplies its rates by Grip. No SurfaceContact = ignores surfaces (flyers).
    /// Airborne (ricochet / pinball trips) = normal grip.
    /// </summary>
    [DefaultExecutionOrder(-50)] // before the movers read Grip
    public partial class SurfaceContact : MonoBehaviour, IDebugInfo
    {
        [Tooltip("Write surface changes to GameLog.")]
        [SerializeField] private bool logChanges = true;

        private IAirborne[] airborneSources;

        /// <summary>Surface under the feet; null = normal floor.</summary>
        public Surface Current { get; private set; }

        public SurfaceGrip Grip => Current != null ? Current.Definition.Grip : SurfaceGrip.Normal;

        /// <summary>Stepped onto a different surface (null = normal floor). For views (skid sounds...).</summary>
        public event Action<Surface> Changed;

        /// <summary>Grip for an optional contact: missing = normal.</summary>
        public static SurfaceGrip GripOf(SurfaceContact contact) => contact != null ? contact.Grip : SurfaceGrip.Normal;

        private void Awake()
        {
            airborneSources = GetComponents<IAirborne>();
            hurtbox = GetComponentInChildren<Hurtbox>();
        }

        private void OnDisable() => Current = null;

        private void FixedUpdate()
        {
            Surface next = IsAirborne() ? null : Surface.At(transform.position); // pivot = feet
            if (next != Current) Enter(next);
            TickBurn(Time.fixedDeltaTime);
        }

        private void Enter(Surface next)
        {
            Current = next;
            untilNextBurn = 0f; // burns at once on a new hot floor
            if (logChanges)
                GameLog.Write(LogCategory.World, next != null
                    ? $"{name} stepped onto {next.Definition.name} ({next.Definition.Grip}{BurnNote(next.Definition)})"
                    : $"{name} back on normal floor", this);
            SafeEvent.Raise(Changed, next, this);
        }

        private bool IsAirborne()
        {
            foreach (IAirborne source in airborneSources)
                if (source != null && source.IsAirborne) return true;
            return false;
        }

        public string DebugTitle => "Surface";

        public void AppendDebugInfo(StringBuilder into)
        {
            if (Current == null) into.AppendLine("normal floor");
            else into.Append(Current.Definition.name).Append(": ").AppendLine(Current.Definition.Grip.ToString());
            AppendBurnInfo(into);
        }
    }
}
