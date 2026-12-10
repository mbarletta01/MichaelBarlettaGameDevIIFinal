using System.Text;
using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>
    /// Signal from other signals ("all 3", "any 2 of 4"). For shared or nested conditions;
    /// a single Gate can already listen to several switches.
    /// </summary>
    public class SignalGroup : WorldSignal
    {
        [SerializeField] private SignalInput input = new SignalInput();

        [Tooltip("Latch on, even if sources turn off.")]
        [SerializeField] private bool staysOn = true;

        // Unlatched groups rebuild from sources; only latched ones are remembered.
        protected override bool CanBeRemembered => staysOn;

        protected override void OnEnable()
        {
            base.OnEnable();
            input.Subscribe(OnSourceChanged);
        }

        protected override void OnDisable()
        {
            input.Unsubscribe();
            base.OnDisable();
        }

        // Sources restore in Awake; settle in Start without effects.
        private void Start() => Evaluate(instant: true);

        private void OnSourceChanged(WorldSignal source) => Evaluate(instant: false);

        private void Evaluate(bool instant)
        {
            bool satisfied = input.IsSatisfied;
            if (IsOn && staysOn) return;
            SetOn(satisfied, input.Describe(), instant);
        }

        public override void AppendDebugInfo(StringBuilder into)
        {
            base.AppendDebugInfo(into);
            into.Append("sources: ").AppendLine(input.Describe());
            input.AppendSources(into);
        }

        // Selected in the editor: lines to what it listens to.
        private void OnDrawGizmosSelected() => input.DrawGizmos(transform.position);
    }
}
