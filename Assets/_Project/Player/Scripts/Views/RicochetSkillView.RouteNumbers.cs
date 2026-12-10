using GarlicGame.Combat; // DebugGUI
using UnityEngine;

namespace GarlicGame.Player
{
    // RicochetSkillView, ROUTE NUMBERS (wind-up): still order numbers over the ringed targets.
    // Fights from 2 (the first has the bold ring + arrow), puzzles from 1. Settings: SpinningTopViewConfig.
    public partial class RicochetSkillView
    {
        private int routeShown; // targets ringed this frame (DrawRoutePreview)
        private int routeSolid; // of those, reachable with this wind-up

        /// <summary>OnGUI: numbers above the rings, with a drop shadow.</summary>
        private void DrawRouteNumbers()
        {
            if (!look.ShowRouteNumbers || routeShown == 0) return;
            float screenScale = DebugGUI.ScreenArea.height / 360f; // sizes are given at the game's 640x360 reference
            int fontSize = Mathf.Max(6, Mathf.RoundToInt(look.RouteNumberFontSize * screenScale));
            int first = skill.PreviewIsPuzzle ? 0 : 1;

            for (int i = first; i < routeShown && i < route.Count; i++)
            {
                if (route[i] == null || route[i].Collider == null) continue;
                Vector3 above = Center(route[i]) + Vector2.up * (RingRadius(route[i]) + 0.45f);
                Color color = i < routeSolid ? Color.white : look.PotentialColor;
                string text = (i + 1).ToString();
                Vector3 shadow = new Vector3(1f, -1f, 0f) / (32f * Mathf.Max(1f, screenScale)); // ~1 screen px
                DebugGUI.WorldLabel(above + shadow, text, new Color(0f, 0f, 0f, 0.8f * color.a), fontSize);
                DebugGUI.WorldLabel(above, text, color, fontSize);
            }
        }
    }
}
