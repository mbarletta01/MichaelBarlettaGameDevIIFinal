using System.Text;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>
    /// Tints a character while a damage over time runs on it (burnt, frozen...), stronger with more stacks.
    /// Colour = the DoT's Damage Type colour. Never changes gameplay.
    /// </summary>
    public class StatusTintView : MonoBehaviour, IDebugInfo
    {
        [Tooltip("Found in children if left empty.")]
        [SerializeField] private Hurtbox hurtbox;
        [Tooltip("Tint at max stacks. 0..1.")]
        [SerializeField, Range(0f, 1f)] private float maxTint = 0.6f;
        [Tooltip("Tint at one stack, as a share of Max Tint.")]
        [SerializeField, Range(0f, 1f)] private float firstStackShare = 0.5f;
        [Tooltip("How fast the tint follows (per s).")]
        [SerializeField, Min(0.1f)] private float fadeSpeed = 4f;
        [Tooltip("Used when the DoT has no Damage Type.")]
        [SerializeField] private Color untypedColor = new Color(0.6f, 0.9f, 0.3f);

        private SpriteEffects effects;
        private DamageOverTimeReceiver receiver; // added by Hurtbox on first DoT
        private float shown;
        private Color color = Color.white;
        private string showing = "none";

        private void Awake()
        {
            if (hurtbox == null) hurtbox = GetComponentInChildren<Hurtbox>();
            effects = SpriteEffects.On(this);
        }

        private void Update()
        {
            if (effects == null || hurtbox == null) return;
            if (receiver == null) receiver = hurtbox.GetComponent<DamageOverTimeReceiver>();

            float target = 0f;
            showing = "none";
            if (receiver != null && receiver.isActiveAndEnabled && receiver.TryGetStrongest(out DamageOverTimeConfig dot, out float fullness))
            {
                target = maxTint * Mathf.Lerp(firstStackShare, 1f, fullness);
                color = dot.DamageType != null ? dot.DamageType.Color : untypedColor;
                showing = dot.name;
            }
            shown = Mathf.MoveTowards(shown, target, fadeSpeed * Time.deltaTime);
            effects.SetStatus(color, shown);
        }

        public string DebugTitle => "Status tint";

        public void AppendDebugInfo(StringBuilder into) => into.AppendLine($"{showing}  {shown:0.00}");
    }
}
