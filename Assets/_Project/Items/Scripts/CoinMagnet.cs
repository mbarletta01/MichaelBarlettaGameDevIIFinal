using System.Text;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Systems
{
    /// <summary>
    /// Pulls coins in from a small radius around its owner and pays them into the owner's purse.
    /// Numbers: LootSettings (Coin Magnet; radius 0 = off). Coins still in their no-collect delay wait.
    /// On the Player prefab, next to an IInteractor (whose purse gets the coins). Co-op: each player's magnet.
    /// </summary>
    public class CoinMagnet : MonoBehaviour, IDebugInfo
    {
        [Tooltip("Pull toward a point this high above the feet (tiles): the body, not the toes.")]
        [SerializeField, Min(0f)] private float centerHeight = 0.3f;

        private IInteractor owner;
        private int pulling;     // coins homing in now (F1)
        private int caughtTotal; // coins caught this scene (F1)

        private Vector2 Center => (Vector2)transform.position + Vector2.up * centerHeight;

        private void Awake() => owner = GetComponent<IInteractor>();

        private void Update()
        {
            LootSettings loot = LootSettings.Current;
            if (owner?.Wallet == null || loot.MagnetRadius <= 0f) return;

            Vector2 center = Center;
            float dt = Time.deltaTime;
            pulling = 0;
            var coins = CoinPickup.All;
            for (int i = coins.Count - 1; i >= 0; i--) // backwards: a caught coin leaves the list
            {
                CoinPickup coin = coins[i];
                if (coin == null || !coin.CanBeTaken) continue;

                if (coin.PulledBy == null)
                {
                    if (!CoinMagnetRules.InRange(coin.transform.position, center, loot.MagnetRadius)) continue;
                    coin.StartPull(this);
                    GameLog.Write(LogCategory.World, $"Coin magnet: {name} pulls a {coin.Value} piece " +
                        $"from {Vector2.Distance(coin.transform.position, center):0.0} tiles", this);
                }
                if (coin.PulledBy != this) continue;

                pulling++;
                if (coin.PullStep(center, dt, loot) && coin.TakeBy(owner)) caughtTotal++;
            }
        }

        public string DebugTitle => "Coin magnet";

        public void AppendDebugInfo(StringBuilder into)
        {
            float radius = LootSettings.Current.MagnetRadius;
            into.Append("radius: ").AppendLine(radius > 0f ? $"{radius:0.##} tiles" : "off");
            into.Append("pulling: ").Append(pulling).Append("   caught: ").AppendLine(caughtTotal.ToString());
        }
    }
}
