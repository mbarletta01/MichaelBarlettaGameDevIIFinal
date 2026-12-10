using System;
using System.Collections.Generic;
using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>
    /// On each player. Registry so others can find players without GameObject.Find. Several in co-op.
    ///   Players          every player
    ///   Nearest(point)   closest standing player (enemy target)
    ///   Lead             player 1: carries between scenes, shown on HUD
    ///   AnyStanding      false = game over
    /// </summary>
    public class CombatTarget : MonoBehaviour
    {
        private static readonly List<CombatTarget> players = new List<CombatTarget>();

        /// <summary>Every player, player 1 first.</summary>
        public static IReadOnlyList<CombatTarget> Players => players;

        /// <summary>A player arrived / left.</summary>
        public static event Action<CombatTarget> Joined;
        public static event Action<CombatTarget> Left;

        private Health health;

        /// <summary>Player number. Scene-placed = 1; CoopJoin numbers the rest.</summary>
        public int Number { get; private set; } = 1;

        /// <summary>Number a joining player (before enabling).</summary>
        public void SetNumber(int number) => Number = Mathf.Max(1, number);

        /// <summary>Out of the fight (dead; no revives yet).</summary>
        public bool IsDown => health != null && health.IsDead;

        /// <summary>Player 1, else whoever is left. Null without players.</summary>
        public static CombatTarget Lead
        {
            get
            {
                foreach (CombatTarget p in players)
                    if (p.Number == 1) return p;
                return players.Count > 0 ? players[0] : null;
            }
        }

        /// <summary>True while at least one player is still standing.</summary>
        public static bool AnyStanding
        {
            get
            {
                foreach (CombatTarget p in players)
                    if (!p.IsDown) return true;
                return false;
            }
        }

        /// <summary>Closest standing player, or null.</summary>
        public static CombatTarget Nearest(Vector2 from)
        {
            CombatTarget best = null;
            float bestDistance = float.MaxValue;
            foreach (CombatTarget p in players)
            {
                if (p.IsDown) continue;
                float d = ((Vector2)p.transform.position - from).sqrMagnitude;
                if (d < bestDistance) { bestDistance = d; best = p; }
            }
            return best;
        }

        /// <summary>Is `body` one of the players?</summary>
        public static bool IsPlayer(GameObject body) => body != null && body.GetComponentInParent<CombatTarget>() != null;

        private void Awake() => health = GetComponentInChildren<Health>();

        private void OnEnable()
        {
            if (players.Contains(this)) return;
            players.Add(this);
            SafeEvent.Raise(Joined, this, this);
        }

        private void OnDisable()
        {
            if (!players.Remove(this)) return;
            SafeEvent.Raise(Left, this, this);
        }

        // Reset statics each run (domain reload may be off).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => players.Clear();
    }
}
