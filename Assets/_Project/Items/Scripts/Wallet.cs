using System;
using GarlicGame.Combat;
using UnityEngine;

namespace GarlicGame.Systems
{
    /// <summary>Money. Coins live in GameSession; this is the player's view plus the starting purse.</summary>
    public class Wallet : MonoBehaviour
    {
        [Tooltip("Starting coins, given once per session. 0 = start broke.")]
        [SerializeField, Min(0)] private int startingCoins;

        public int Coins => GameSession.Instance.Coins;
        public event Action Changed;

        private void Awake()
        {
            GameSession session = GameSession.Instance;
            if (session.StartingCoinsGiven) return;
            session.StartingCoinsGiven = true;
            session.AddCoins(startingCoins);
        }

        private void OnEnable() => GameSession.Instance.CoinsChanged += OnCoinsChanged;

        private void OnDisable()
        {
            // Current, not Instance: never create during teardown.
            if (GameSession.Current != null) GameSession.Current.CoinsChanged -= OnCoinsChanged;
        }

        private void OnCoinsChanged() => SafeEvent.Raise(Changed, this);

        public bool CanAfford(int amount) => GameSession.Instance.CanAfford(amount);

        /// <summary>Take money if enough. False = unchanged.</summary>
        public bool TrySpend(int amount) => GameSession.Instance.TrySpend(amount);

        public void Add(int amount) => GameSession.Instance.AddCoins(amount);
    }
}
