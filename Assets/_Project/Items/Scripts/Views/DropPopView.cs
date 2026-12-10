using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Systems
{
    /// <summary>
    /// Hop-out of a dropped pickup: the Visual child arcs from the drop spot to where the pickup already is.
    /// View only; the pickup itself sits at its landing spot from the start. Timing: LootSettings.
    /// </summary>
    public class DropPopView : MonoBehaviour
    {
        [Tooltip("Moved during the hop. Usually the Visual child.")]
        [SerializeField] private Transform visual;

        private IPoppedDrop drop;

        private void Awake() => drop = GetComponent<IPoppedDrop>();

        private void LateUpdate()
        {
            if (drop == null || visual == null) return;
            LootSettings settings = LootSettings.Current;
            float t = Mathf.Clamp01(drop.Age / settings.PopSeconds);
            Vector2 start = drop.PoppedFrom - (Vector2)transform.position;
            Vector2 ground = Vector2.Lerp(start, Vector2.zero, t);
            float lift = settings.PopHeight * 4f * t * (1f - t); // parabola, peak at half way
            visual.localPosition = new Vector3(ground.x, ground.y + lift, 0f);
            if (t >= 1f) enabled = false; // landed: nothing left to draw
        }
    }
}
