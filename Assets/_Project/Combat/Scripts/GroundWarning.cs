using System;
using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>What's coming, for colour. One per kind of danger the player must read apart.</summary>
    public enum GroundWarningKind { Thrown, AddLanding, Meteor, Crusher, Lingering, Explosion }

    /// <summary>
    /// A danger area on the ground: something about to land, or a lingering hazard.
    /// Gameplay implements it and announces it (GroundWarnings); GroundWarningsView draws it.
    /// </summary>
    public interface IGroundWarning
    {
        GroundWarningKind Kind { get; }
        Vector2 Center { get; }
        float Radius { get; }

        /// <summary>Incoming: 0 when it appears, 1 at impact. Lingering: 1 at the start, 0 when it ends.</summary>
        float Progress { get; }

        /// <summary>Game s until impact (incoming) or until it ends (lingering).</summary>
        float TimeLeft { get; }

        /// <summary>Stopped following the player: where it lands now.</summary>
        bool Locked { get; }

        /// <summary>Height of the falling thing above Center (tiles), for its shadow. Below 0 = no shadow.</summary>
        float FallHeight { get; }
    }

    /// <summary>Where ground warnings announce themselves. Views listen.</summary>
    public static class GroundWarnings
    {
        /// <summary>A warning started.</summary>
        public static event Action<IGroundWarning> Appeared;

        /// <summary>A warning is over. True = it landed (impact), false = removed or ran out.</summary>
        public static event Action<IGroundWarning, bool> Ended;

        public static void Announce(IGroundWarning warning) => SafeEvent.Raise(Appeared, warning);
        public static void End(IGroundWarning warning, bool impact) => SafeEvent.Raise(Ended, warning, impact);

        // Domain reload may be off: forget old listeners each Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Appeared = null;
            Ended = null;
        }
    }
}
