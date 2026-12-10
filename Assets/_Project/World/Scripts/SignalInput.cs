using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>
    /// Reactor's "listen to these signals" field: sources, rule (All / Any / At Least N, invertible),
    /// one IsSatisfied answer plus a change callback. Rule: SignalRules (tested).
    /// </summary>
    [Serializable]
    public class SignalInput
    {
        [Tooltip("Signals to listen to (anything with a WorldSignal).")]
        [SerializeField] private List<WorldSignal> sources = new List<WorldSignal>();

        [Tooltip("All = every source. Any = one. At Least = number below.")]
        [SerializeField] private SignalMode mode = SignalMode.All;

        [Tooltip("Only for At Least: how many sources must be on.")]
        [SerializeField, Min(1)] private int atLeast = 1;

        [Tooltip("Invert: satisfied while NOT met.")]
        [SerializeField] private bool invert;

        private Action<WorldSignal> onSourceChanged;

        public IReadOnlyList<WorldSignal> Sources => sources;

        public int OnCount
        {
            get
            {
                int count = 0;
                foreach (WorldSignal source in sources) if (source != null && source.IsOn) count++;
                return count;
            }
        }

        public int Total
        {
            get
            {
                int count = 0;
                foreach (WorldSignal source in sources) if (source != null) count++;
                return count;
            }
        }

        public bool IsSatisfied => SignalRules.IsSatisfied(OnCount, Total, mode, atLeast, invert);

        /// <summary>Log / overlay text ("2/3 on, needs all").</summary>
        public string Describe()
        {
            string needs = mode == SignalMode.All ? "all" : mode == SignalMode.Any ? "any" : $"{atLeast}";
            return $"{OnCount}/{Total} on, needs {needs}{(invert ? " (inverted)" : "")}";
        }

        /// <summary>Start listening (OnEnable). Pair with Unsubscribe.</summary>
        public void Subscribe(Action<WorldSignal> callback)
        {
            Unsubscribe();
            onSourceChanged = callback;
            foreach (WorldSignal source in sources) if (source != null) source.Changed += onSourceChanged;
        }

        public void Unsubscribe()
        {
            if (onSourceChanged == null) return;
            foreach (WorldSignal source in sources) if (source != null) source.Changed -= onSourceChanged;
            onSourceChanged = null;
        }

        /// <summary>Editor wiring lines: green = on, grey = off.</summary>
        public void DrawGizmos(Vector3 from)
        {
            foreach (WorldSignal source in sources)
            {
                if (source == null) continue;
                Gizmos.color = source.IsOn ? new Color(0.4f, 1f, 0.5f) : new Color(0.7f, 0.7f, 0.7f, 0.8f);
                Gizmos.DrawLine(from, source.transform.position);
            }
        }

        /// <summary>One line per source for the F1 overlay.</summary>
        public void AppendSources(StringBuilder into)
        {
            foreach (WorldSignal source in sources)
                if (source != null) into.Append("  ").Append(source.IsOn ? "[x] " : "[ ] ").AppendLine(source.name);
        }
    }
}
