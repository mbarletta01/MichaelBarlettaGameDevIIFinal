using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>Temporary IMGUI debug text for greybox scenes. Call only from OnGUI.</summary>
    public static class DebugGUI
    {
        // Cached style: OnGUI runs several times a frame.
        private static GUIStyle centeredLabel;
        private static GUIStyle rightLabel;
        private static bool? showDebugText;

        /// <summary>
        /// Debug-only text is drawn only while on. Default from DebugSettings; F2 toggles.
        /// Player-facing text never checks it. Always off where debug tools aren't allowed (public builds).
        /// </summary>
        public static bool ShowDebugText
        {
            get
            {
                if (!showDebugText.HasValue)
                    showDebugText = GameLog.Settings != null && GameLog.Settings.DebugTextStartsVisible;
                return showDebugText.Value && DebugTools.Allowed; // public builds: never, whatever the settings say
            }
            set => showDebugText = value;
        }

        // Reset to the DebugSettings default every Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => showDebugText = null;

        /// <summary>Game picture rect in GUI coords, inside the pixel-perfect black bars.</summary>
        public static Rect ScreenArea
        {
            get
            {
                Camera cam = Camera.main;
                if (cam == null) return new Rect(0f, 0f, Screen.width, Screen.height);

                Rect view = cam.pixelRect; // screen space: y counts up from the bottom
                return new Rect(view.x, Screen.height - view.yMax, view.width, view.height);
            }
        }

        /// <summary>Shared centered label style (OnGUI only).</summary>
        public static GUIStyle CenteredLabel
        {
            get
            {
                if (centeredLabel == null)
                    centeredLabel = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter };
                return centeredLabel;
            }
        }

        /// <summary>Shared right-aligned label style (OnGUI only).</summary>
        public static GUIStyle RightLabel
        {
            get
            {
                if (rightLabel == null)
                    rightLabel = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperRight };
                return rightLabel;
            }
        }

        /// <summary>One top-left debug line. 0 = player HP, energy 1, ricochet 2, pinball 3, spin 4.</summary>
        public static Rect CornerLine(int line, float width = 420f)
        {
            Rect screen = ScreenArea;
            return new Rect(screen.x + 10f, screen.y + 10f + line * 20f, width, 22f);
        }

        /// <summary>Plain filled bar (0..1). OnGUI only.</summary>
        public static void Bar(Rect rect, float fraction, Color fill)
        {
            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.5f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = fill;
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width * Mathf.Clamp01(fraction), rect.height), Texture2D.whiteTexture);
            GUI.color = old;
        }

        /// <summary>Small bar (0..1) at a world position. `marker` (0..1, negative = none) draws a line. OnGUI only.</summary>
        public static void WorldBar(Vector3 worldPosition, float fraction, Color fill, float width = 40f, float height = 5f,
            float marker = -1f, Color markerColor = default)
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 screen = cam.WorldToScreenPoint(worldPosition);
            if (screen.z < 0f) return; // behind the camera

            var rect = new Rect(screen.x - width / 2f, Screen.height - screen.y - height / 2f, width, height);
            Bar(rect, fraction, fill);
            if (marker < 0f) return;

            Color old = GUI.color;
            GUI.color = markerColor;
            GUI.DrawTexture(new Rect(rect.x + rect.width * Mathf.Clamp01(marker) - 1f, rect.y - 2f, 2f, rect.height + 4f),
                Texture2D.whiteTexture);
            GUI.color = old;
        }

        private static GUIStyle sizedLabel;

        /// <summary>Bold coloured WorldLabel at a font size (0 = default).</summary>
        public static void WorldLabel(Vector3 worldPosition, string text, Color color, int fontSize, float width = 200f, float height = 44f)
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 screen = cam.WorldToScreenPoint(worldPosition);
            if (screen.z < 0f) return;

            if (sizedLabel == null)
                sizedLabel = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, fontStyle = FontStyle.Bold };
            sizedLabel.fontSize = fontSize;
            Color old = GUI.color;
            GUI.color = color;
            GUI.Label(new Rect(screen.x - width / 2f, Screen.height - screen.y - 10f, width, height), text, sizedLabel);
            GUI.color = old;
        }

        /// <summary>Draw a sprite fitted and centred in a rect; works with sliced sheets. OnGUI only.</summary>
        public static void Sprite(Rect rect, Sprite sprite)
        {
            if (sprite == null || sprite.texture == null) return;
            Rect source = sprite.textureRect;
            float scale = Mathf.Min(rect.width / source.width, rect.height / source.height);
            var size = new Vector2(source.width * scale, source.height * scale);
            var drawn = new Rect(rect.center - size * 0.5f, size);
            Texture2D texture = sprite.texture;
            var uv = new Rect(source.x / texture.width, source.y / texture.height,
                source.width / texture.width, source.height / texture.height);
            GUI.DrawTextureWithTexCoords(drawn, texture, uv);
        }

        /// <summary>Filled rectangle. OnGUI only.</summary>
        public static void Fill(Rect rect, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }

        /// <summary>Centered text at a world position.</summary>
        public static void WorldLabel(Vector3 worldPosition, string text, float width = 100f, float height = 40f)
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            Vector3 screen = cam.WorldToScreenPoint(worldPosition);
            if (screen.z < 0f) return; // behind the camera

            // Screen y is bottom-up, GUI y is top-down.
            var rect = new Rect(screen.x - width / 2f, Screen.height - screen.y - 10f, width, height);
            GUI.Label(rect, text, CenteredLabel);
        }
    }
}
