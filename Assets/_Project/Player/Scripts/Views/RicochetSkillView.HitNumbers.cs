using System.Collections.Generic;
using GarlicGame.Combat;
using UnityEngine;

namespace GarlicGame.Player
{
    // RicochetSkillView, HIT NUMBERS (wind-up preview only): each target pops 1, 2, 3… on its preview beat. Rises, fades,
    // grows per hit. Unlike damage numbers on purpose. Real time. Settings: SpinningTopViewConfig.
    // Real art: swap the text for numeral sprites.
    public partial class RicochetSkillView
    {
        private struct HitNumber
        {
            public Vector2 Position; // world, where it appeared
            public float Born;       // real time it appeared
            public int Number;
            public Color Color;
        }

        private readonly List<HitNumber> hitNumbers = new List<HitNumber>();
        private GUIStyle hitNumberStyle;

        private void PopHitNumber(int number, Vector2 at, Color color)
        {
            if (!look.ShowHitNumbers) return;
            hitNumbers.Add(new HitNumber
            {
                Position = at + Vector2.up * look.HitNumberHeight,
                Born = Time.unscaledTime,
                Number = number,
                Color = color,
            });
        }

        /// <summary>OnGUI: live numbers, with drop shadow.</summary>
        private void DrawHitNumbers()
        {
            if (hitNumbers.Count == 0) return;
            Camera cam = Camera.main;
            if (cam == null) return;
            if (hitNumberStyle == null)
                hitNumberStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };

            float screenScale = DebugGUI.ScreenArea.height / 360f; // sizes are given at the game's 640x360 reference
            float now = Time.unscaledTime;
            for (int i = hitNumbers.Count - 1; i >= 0; i--)
            {
                HitNumber n = hitNumbers[i];
                float age = now - n.Born;
                if (age > look.HitNumberLifetime)
                {
                    if (Event.current.type == EventType.Repaint) hitNumbers.RemoveAt(i);
                    continue;
                }

                Vector3 screen = cam.WorldToScreenPoint(n.Position + Vector2.up * (look.HitNumberRise * age));
                if (screen.z < 0f) continue;

                float pop = Mathf.Lerp(look.HitNumberPopScale, 1f, Mathf.Clamp01(age / look.HitNumberPopTime));
                float size = Mathf.Min(look.HitNumberFontSize + look.HitNumberGrowPerHit * (n.Number - 1), look.HitNumberMaxFontSize);
                hitNumberStyle.fontSize = Mathf.Max(6, Mathf.RoundToInt(size * screenScale * pop));
                float fade = 1f - Mathf.InverseLerp(look.HitNumberLifetime * 0.6f, look.HitNumberLifetime, age);

                var rect = new Rect(Mathf.Round(screen.x - 60f), Mathf.Round(Screen.height - screen.y - 25f), 120f, 50f);
                float shadow = Mathf.Max(1f, Mathf.Round(screenScale));
                DrawHitNumberText(new Rect(rect.x + shadow, rect.y + shadow, rect.width, rect.height), n.Number,
                    new Color(0f, 0f, 0f, 0.8f * fade));
                DrawHitNumberText(rect, n.Number, new Color(n.Color.r, n.Color.g, n.Color.b, n.Color.a * fade));
            }
        }

        private void DrawHitNumberText(Rect rect, int number, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.Label(rect, number.ToString(), hitNumberStyle);
            GUI.color = old;
        }
    }
}
