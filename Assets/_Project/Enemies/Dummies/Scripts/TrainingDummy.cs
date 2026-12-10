using System.Collections;
using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>Punching bag: shows HP and last hit, refills after "dying". No AI.</summary>
    [RequireComponent(typeof(Health))]
    public class TrainingDummy : MonoBehaviour, IGuiDrawer
    {
        [Tooltip("Seconds after reaching 0 HP before it refills.")]
        [SerializeField, Min(0f)] private float refillDelay = 1f;
        [SerializeField] private bool showDebugLabel = true;

        private Health health;
        private float lastHitAmount;
        private float lastHitTime = -10f;

        private void Awake()
        {
            health = GetComponent<Health>();
        }

        private void OnEnable()
        {
            ImmediateGui.Add(this);
            health.Damaged += OnDamaged;
            health.Died += OnDied;
        }

        private void OnDisable()
        {
            ImmediateGui.Remove(this);
            health.Damaged -= OnDamaged;
            health.Died -= OnDied;
        }

        private void OnDamaged(float amount, HitInfo hit)
        {
            lastHitAmount = amount;
            lastHitTime = Time.unscaledTime;
        }

        private void OnDied() => StartCoroutine(RefillAfterDelay());

        private IEnumerator RefillAfterDelay()
        {
            yield return new WaitForSeconds(refillDelay);
            health.RestoreFull();
        }

        // Debug label; replace with real UI later.
        public void DrawGui()
        {
            if (!showDebugLabel || !DebugGUI.ShowDebugText) return; // debug text (F2)
            string text = health.IsDead ? "KO" : $"{health.Current:0}/{health.Max:0}";
            if (Time.unscaledTime - lastHitTime < 0.6f) text += $"\n-{lastHitAmount:0}";
            DebugGUI.WorldLabel(transform.position + Vector3.up * (BodyScale.Size(transform) + 0.4f), text, 80f);
        }
    }
}
