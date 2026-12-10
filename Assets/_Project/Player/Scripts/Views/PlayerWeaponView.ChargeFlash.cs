using GarlicGame.Combat;
using GarlicGame.Systems;
using UnityEngine;

namespace GarlicGame.Player
{
    // PlayerWeaponView, FULL CHARGE FLASH: body flashes once when the heavy reaches full charge (PlayerAttack.ChargeFull,
    // timed by the move's Full Charge Time). Look: WeaponViewConfig. Sound: PlayerSoundsView.
    public partial class PlayerWeaponView
    {
        private SpriteEffects bodyEffects;
        private float chargeFlashUntil = -1f; // real time

        private void OnChargeFull()
        {
            if (look.FullChargeFlashTime <= 0f) return;
            if (bodyEffects == null) bodyEffects = SpriteEffects.On(this);
            if (bodyEffects == null) return;
            float amount = PlayerOptions.ReduceFlashing ? look.FullChargeFlashReduced : 1f;
            bodyEffects.SetFlash(look.FullChargeFlashColor, amount);
            chargeFlashUntil = Time.unscaledTime + look.FullChargeFlashTime;
        }

        /// <summary>Every LateUpdate: end the flash on time.</summary>
        private void UpdateChargeFlash()
        {
            if (chargeFlashUntil < 0f || Time.unscaledTime < chargeFlashUntil) return;
            chargeFlashUntil = -1f;
            if (bodyEffects != null) bodyEffects.SetFlash(look.FullChargeFlashColor, 0f);
        }
    }
}
