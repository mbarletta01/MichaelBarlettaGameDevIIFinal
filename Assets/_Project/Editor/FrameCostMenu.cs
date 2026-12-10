using GarlicGame.Systems;
using UnityEditor;
using UnityEngine;

namespace GarlicGame.EditorTools
{
    /// <summary>GarlicGame > Measure Frame Cost: in Play mode, records 10 s (after 2 s warm-up) and prints "[FrameCost]".</summary>
    public static class FrameCostMenu
    {
        [MenuItem("GarlicGame/Measure Frame Cost (10 s, Play mode)", priority = 27)]
        public static void Measure()
        {
            if (!Application.isPlaying) { Debug.LogWarning("[FrameCost] Enter Play mode first."); return; }
            FrameCostProbe.Run(10f, 2f, "menu");
        }

        [MenuItem("GarlicGame/Measure Frame Cost (10 s, Play mode)", validate = true)]
        private static bool CanMeasure() => Application.isPlaying && !FrameCostProbe.Running;
    }
}
