using System.Collections.Generic;
using UnityEngine;

namespace GarlicGame.Systems
{
    /// <summary>
    /// Camera moves on top of the follow: held zoom-in + lean, and zoom punches. Only GameCamera applies them.
    ///   Hold   latest holder wins; releasing falls back to the previous (or normal).
    ///   Punch  quick zoom-in that springs back, on top of the hold.
    /// Zoom 1 = normal, 1.1 = 10% closer. No zooming out. Real time.
    /// </summary>
    public static class CameraEffects
    {
        private struct Hold
        {
            public object Owner;
            public float Zoom;
            public Vector2 Lean;
        }

        private static readonly List<Hold> Holds = new List<Hold>();
        private static float easeSeconds;           // ease speed toward the current target
        private static float holdZoom = 1f;         // the eased hold zoom, without the punch
        private static Vector2 lean;                // the eased lean, in tiles
        private static float punchAmount, punchSeconds, punchAge = float.PositiveInfinity;

        /// <summary>The zoom to show this frame (1 = normal).</summary>
        public static float Zoom => holdZoom * (1f + PunchNow);

        /// <summary>Camera offset from the player this frame (tiles).</summary>
        public static Vector2 Lean => lean;

        /// <summary>Current holder (F1 overlay), or null.</summary>
        public static object HeldBy => Holds.Count > 0 ? Holds[Holds.Count - 1].Owner : null;

        /// <summary>Start / update `owner`'s hold. Call every frame; `ease` ≈ seconds (0 = snap).</summary>
        public static void SetHold(object owner, float zoom, Vector2 leanTiles, float ease)
        {
            int i = IndexOf(owner);
            var hold = new Hold { Owner = owner, Zoom = Mathf.Max(1f, zoom), Lean = leanTiles };
            if (i >= 0) Holds[i] = hold;
            else Holds.Add(hold);
            easeSeconds = ease;
        }

        /// <summary>Release `owner`'s hold; eases back over `ease`.</summary>
        public static void Release(object owner, float ease)
        {
            int i = IndexOf(owner);
            if (i < 0) return;
            Holds.RemoveAt(i);
            easeSeconds = ease;
        }

        /// <summary>Zoom-in punch by `amount` (0.05 = 5%) over `seconds`. Weaker never cuts a stronger short.</summary>
        public static void Punch(float amount, float seconds)
        {
            if (amount <= 0f || seconds <= 0f || amount < PunchNow) return;
            punchAmount = amount;
            punchSeconds = seconds;
            punchAge = 0f;
        }

        /// <summary>Called by GameCamera each frame, unscaled time.</summary>
        public static void Tick(float realDeltaTime)
        {
            float targetZoom = 1f;
            Vector2 targetLean = Vector2.zero;
            if (Holds.Count > 0)
            {
                Hold top = Holds[Holds.Count - 1];
                targetZoom = top.Zoom;
                targetLean = top.Lean;
            }

            // Exponential ease: ~63% per `easeSeconds`, no overshoot.
            float t = easeSeconds <= 0f ? 1f : 1f - Mathf.Exp(-realDeltaTime / easeSeconds);
            holdZoom = Mathf.Lerp(holdZoom, targetZoom, t);
            lean = Vector2.Lerp(lean, targetLean, t);
            punchAge += realDeltaTime;
        }

        /// <summary>Render resolution for `zoom`: reference / zoom, rounded to even, same aspect.</summary>
        public static Vector2Int ZoomedReference(Vector2Int reference, float zoom)
        {
            if (zoom <= 1.0001f || reference.y <= 0) return reference;
            int height = Mathf.Max(2, Mathf.RoundToInt(reference.y / zoom / 2f) * 2);
            int width = Mathf.Max(2, Mathf.RoundToInt(height * (float)reference.x / reference.y / 2f) * 2);
            return new Vector2Int(width, height);
        }

        // Punch falloff: (1 - t)².
        private static float PunchNow
        {
            get
            {
                if (punchAge >= punchSeconds) return 0f;
                float left = 1f - punchAge / punchSeconds;
                return punchAmount * left * left;
            }
        }

        private static int IndexOf(object owner)
        {
            for (int i = 0; i < Holds.Count; i++)
                if (ReferenceEquals(Holds[i].Owner, owner)) return i;
            return -1;
        }

        // Reset each Play (domain reload may be off).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Holds.Clear();
            easeSeconds = 0f;
            holdZoom = 1f;
            lean = Vector2.zero;
            punchAge = float.PositiveInfinity;
        }
    }
}
