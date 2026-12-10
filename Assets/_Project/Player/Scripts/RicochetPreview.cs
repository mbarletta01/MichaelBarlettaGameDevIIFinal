using System.Collections.Generic;
using UnityEngine;

namespace GarlicGame.Player
{
    /// <summary>The ricochet's wind-up preview data. PlayerRicochetSkill implements; RicochetSkillView draws. Only link between them.</summary>
    public interface IRicochetPreview
    {
        /// <summary>Winding up.</summary>
        bool IsPreviewing { get; }

        /// <summary>Wind-up power 0..1, and whether release would launch.</summary>
        float Charge { get; }
        bool MinWindUpReached { get; }

        /// <summary>Hits a release now would make, in order. Read-only, once per frame.</summary>
        IReadOnlyList<RicochetBeat> PredictBeats();

        /// <summary>Path a release now would fly, one leg per beat, real trip motion. Read-only, once per frame.</summary>
        IReadOnlyList<RicochetPathLeg> PredictPath();
    }

    /// <summary>One predicted leg.</summary>
    public struct RicochetPathLeg
    {
        public int Number;                    // hit it ends on
        public IReadOnlyList<Vector2> Points; // set-off to touch
        public float Start;                   // s from launch
        public float Duration;                // the beat
        public bool Faint;                    // needs a longer wind-up
    }

    /// <summary>One predicted hit.</summary>
    public struct RicochetBeat
    {
        public int Number;     // 1, 2, 3…
        public Vector2 Center; // target centre
        public float Radius;   // ring radius
        public float Time;     // s from launch (freezes not counted)
        public float Gap;      // s since the previous hit
        public bool Faint;     // needs a longer wind-up
    }
}
