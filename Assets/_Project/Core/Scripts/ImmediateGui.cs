using System;
using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>Something drawn with IMGUI (debug text, damage numbers, fades). Drawn by ImmediateGui.</summary>
    public interface IGuiDrawer
    {
        /// <summary>Draw with plain GUI calls (no GUILayout). Called for every IMGUI event, like OnGUI.</summary>
        void DrawGui();
    }

    /// <summary>
    /// The game's one OnGUI. Unity pays a setup cost (time + garbage) for every script with its own OnGUI,
    /// every event; one OnGUI calling every drawer pays it once. Drawers join in OnEnable, leave in OnDisable.
    /// Lower order draws first (underneath). Self-creating in Play mode.
    /// </summary>
    public class ImmediateGui : MonoBehaviour
    {
        /// <summary>Draw orders: world and HUD text, then the F1 overlay, then the scene fade on top of all.</summary>
        public const int OrderDefault = 0, OrderOverlay = 1000, OrderFade = 10000;

        private static readonly List<(IGuiDrawer drawer, int order)> Drawers = new List<(IGuiDrawer, int)>();
        private static readonly ProfilerMarker DrawMarker = new ProfilerMarker("Garlic.ImmediateGui.Draw");
        private static ImmediateGui instance;

        /// <summary>Drawers registered now (F1 / tests).</summary>
        public static int Count => Drawers.Count;

        // Domain reload may be off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Drawers.Clear();
            instance = null;
        }

        public static void Add(IGuiDrawer drawer, int order = OrderDefault)
        {
            if (drawer == null) return;
            Remove(drawer);
            int at = Drawers.Count;
            while (at > 0 && Drawers[at - 1].order > order) at--; // stable: same order keeps join order
            Drawers.Insert(at, (drawer, order));
            EnsureInstance();
        }

        public static void Remove(IGuiDrawer drawer)
        {
            for (int i = Drawers.Count - 1; i >= 0; i--)
                if (ReferenceEquals(Drawers[i].drawer, drawer)) Drawers.RemoveAt(i);
        }

        private static void EnsureInstance()
        {
            if (instance != null || !Application.isPlaying) return; // never leave an object in an edited scene
            var go = new GameObject("[ImmediateGui]");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<ImmediateGui>();
        }

        private void Awake() => useGUILayout = false; // drawers use plain GUI only: skip the layout pass

        private void OnGUI()
        {
            using var _ = DrawMarker.Auto();
            // Index loop: a drawer may leave (disable) while drawing.
            for (int i = 0; i < Drawers.Count; i++)
            {
                IGuiDrawer drawer = Drawers[i].drawer;
                if (drawer is UnityEngine.Object o && o == null) continue; // destroyed without OnDisable
                try { drawer.DrawGui(); }
                catch (ExitGUIException) { throw; }
                catch (Exception e) { Debug.LogException(e, drawer as UnityEngine.Object); } // one broken drawer doesn't hide the rest
            }
        }
    }
}
