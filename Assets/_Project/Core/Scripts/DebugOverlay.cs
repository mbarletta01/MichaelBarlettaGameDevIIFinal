using System.Collections.Generic;
using System.Text;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GarlicGame.Systems
{
    /// <summary>
    /// F1 live debug overlay.
    ///   left  — live values from IDebugInfo components (state, energy, skills...)
    ///   right — recent GameLog lines
    /// On the Main Camera (GameSystems). Read-only placeholder IMGUI.
    /// </summary>
    public class DebugOverlay : MonoBehaviour, IGuiDrawer
    {
        [SerializeField] private Key toggleKey = Key.F1;
        [Tooltip("Toggle debug-only text (DebugGUI.ShowDebugText).")]
        [SerializeField] private Key debugTextKey = Key.F2;
        [Tooltip("Cheat: auto-PERFECT timed presses (DebugTools.AutoPerfect).")]
        [SerializeField] private Key autoPerfectKey = Key.F3;
        [SerializeField, Min(200f)] private float columnWidth = 420f;
        [Tooltip("List world objects within this range (tiles).")]
        [SerializeField, Min(0f)] private float worldInfoRange = 8f;
        [Tooltip("At most this many world objects are listed, nearest first.")]
        [SerializeField, Min(0)] private int maxWorldEntries = 4;

        private bool open;
        private readonly StringBuilder text = new StringBuilder();
        private GUIStyle style;

        private void Awake()
        {
            open = DebugTools.Allowed && GameLog.Settings != null && GameLog.Settings.OverlayStartsOpen; // public builds: never open
        }

        private void Update()
        {
            if (Keyboard.current == null || !DebugTools.Allowed) return; // public builds: no debug overlay
            if (toggleKey != Key.None && Keyboard.current[toggleKey].wasPressedThisFrame)
                open = !open;
            if (debugTextKey != Key.None && Keyboard.current[debugTextKey].wasPressedThisFrame)
            {
                DebugGUI.ShowDebugText = !DebugGUI.ShowDebugText;
                GameLog.Write(LogCategory.State, $"Debug text {(DebugGUI.ShowDebugText ? "shown" : "hidden")} ({debugTextKey})", this);
            }
            if (autoPerfectKey != Key.None && Keyboard.current[autoPerfectKey].wasPressedThisFrame)
            {
                DebugTools.AutoPerfect = !DebugTools.AutoPerfect;
                GameLog.Write(LogCategory.Timing, $"CHEAT auto-perfect {(DebugTools.AutoPerfect ? "ON" : "off")} ({autoPerfectKey})", this);
            }
        }

        // Nearby switches, gates, blocks, plates: why is this door shut?
        private readonly List<MonoBehaviour> nearby = new List<MonoBehaviour>();

        private void AppendNearbyWorldObjects(CombatTarget player)
        {
            if (player == null || maxWorldEntries <= 0) return;
            Vector2 at = player.transform.position;
            nearby.Clear();
            foreach (MonoBehaviour entry in WorldDebugList.All)
                if (entry != null && Vector2.Distance(entry.transform.position, at) <= worldInfoRange) nearby.Add(entry);
            nearby.Sort((a, b) => Vector2.Distance(a.transform.position, at).CompareTo(Vector2.Distance(b.transform.position, at)));

            for (int i = 0; i < nearby.Count && i < maxWorldEntries; i++)
            {
                var info = (IDebugInfo)nearby[i];
                text.AppendLine().Append("<b>").Append(info.DebugTitle).AppendLine("</b> (world)");
                info.AppendDebugInfo(text);
            }
        }

        // Every enemy guard in the scene: current / max (GuardMeter).
        private void AppendGuards()
        {
            if (GuardMeter.Active.Count == 0) return;
            text.AppendLine().AppendLine("<b>Enemy guards</b>");
            foreach (GuardMeter guard in GuardMeter.Active)
                if (guard != null) text.Append(guard.name).Append(": ").AppendLine(guard.Summary());
        }

        private void OnEnable() => ImmediateGui.Add(this, ImmediateGui.OrderOverlay);

        private void OnDisable() => ImmediateGui.Remove(this);

        public void DrawGui()
        {
            if (!DebugTools.Allowed) return; // public builds: nothing to draw
            if (DebugTools.AutoPerfect) // always visible while on: easy to forget
                GUI.Label(new Rect(DebugGUI.ScreenArea.center.x - 80f, DebugGUI.ScreenArea.y + 8f, 160f, 22f),
                    $"<color=#ffd84a><b>AUTO-PERFECT ({autoPerfectKey})</b></color>",
                    new GUIStyle(GUI.skin.label) { richText = true, alignment = TextAnchor.MiddleCenter, fontSize = 14 });
            if (!open) return;
            if (style == null) style = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true, richText = true };

            Rect screen = DebugGUI.ScreenArea;
            float top = screen.y + 120f; // below the top-left status lines
            float height = screen.height - 220f;

            // Left: live values from the player.
            text.Clear();
            text.AppendLine($"<b>LIVE VALUES</b>   ({toggleKey} hides, {debugTextKey} = debug text, {autoPerfectKey} = auto-perfect " +
                $"{(DebugTools.AutoPerfect ? "ON" : "off")})");
            CombatTarget player = CombatTarget.Lead; // co-op: player 1's values
            if (player == null)
            {
                text.AppendLine("no player in this scene");
            }
            else
            {
                foreach (IDebugInfo info in player.GetComponents<IDebugInfo>())
                {
                    text.AppendLine().Append("<b>").Append(info.DebugTitle).AppendLine("</b>");
                    info.AppendDebugInfo(text);
                }
            }
            // Plus game-wide IDebugInfo systems on this prefab.
            foreach (IDebugInfo info in transform.root.GetComponentsInChildren<IDebugInfo>())
            {
                text.AppendLine().Append("<b>").Append(info.DebugTitle).AppendLine("</b>");
                info.AppendDebugInfo(text);
            }
            AppendNearbyWorldObjects(player);
            AppendGuards();
            DrawPanel(new Rect(screen.x + 10f, top, columnWidth, height), text.ToString());

            // Right: the most recent GameLog lines, newest at the bottom.
            text.Clear();
            text.AppendLine("<b>RECENT EVENTS</b>   (also in the Console; categories: Resources/DebugSettings)");
            var lines = GameLog.RecentLines;
            int show = GameLog.Settings != null ? GameLog.Settings.OverlayLines : 18;
            for (int i = Mathf.Max(0, lines.Count - show); i < lines.Count; i++) text.AppendLine(lines[i]);
            DrawPanel(new Rect(screen.xMax - columnWidth - 10f, top, columnWidth, height), text.ToString());
        }

        private void DrawPanel(Rect rect, string content)
        {
            DebugGUI.Fill(rect, new Color(0f, 0f, 0f, 0.7f));
            GUI.Label(new Rect(rect.x + 8f, rect.y + 6f, rect.width - 16f, rect.height - 12f), content, style);
        }
    }
}
