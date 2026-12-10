using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Systems
{
    /// <summary>
    /// Coin look: colour and size by value (LootSettings), blink before vanishing.
    /// Reduce Flashing option = a soft fade instead of on / off. View only.
    /// </summary>
    [RequireComponent(typeof(CoinPickup))]
    public class CoinView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer sprite;

        private CoinPickup coin;
        private Color baseColor;

        private void Awake() => coin = GetComponent<CoinPickup>();

        private void Start()
        {
            if (sprite == null) return;
            LootSettings.CoinPiece look = LootSettings.Current.PieceFor(coin.Value);
            baseColor = look.Color;
            sprite.color = baseColor;
            sprite.transform.localScale = new Vector3(look.Size, look.Size, 1f);
        }

        private void LateUpdate()
        {
            if (sprite == null) return;
            LootSettings settings = LootSettings.Current;
            float left = coin.TimeLeft;
            if (left > settings.CoinBlinkStart) return;

            float phase = left / settings.CoinBlinkPeriod;
            if (PlayerOptions.ReduceFlashing)
            {
                // Smooth pulse between min alpha and full.
                float wave = 0.5f + 0.5f * Mathf.Cos(phase * Mathf.PI);
                Color c = baseColor;
                c.a = Mathf.Lerp(settings.CoinFadeMinAlpha, 1f, wave);
                sprite.enabled = true;
                sprite.color = c;
            }
            else
            {
                sprite.enabled = Mathf.FloorToInt(phase) % 2 == 0;
            }
        }
    }
}
