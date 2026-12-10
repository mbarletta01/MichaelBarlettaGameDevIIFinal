using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Weapons
{
    /// <summary>Bow heavy: charged railgun beam through every enemy in line, to a wall or range. PierceShotMove.</summary>
    [CreateAssetMenu(fileName = "PierceShot", menuName = "GarlicGame/Weapons/Pierce Shot Move (charged)")]
    public class PierceShotMoveSettings : ChargedMoveSettings
    {
        [Header("Shot")]
        [Tooltip("How far the beam goes, tiles (walls stop it sooner).")]
        [SerializeField, Min(0.5f)] private float range = 12f;
        [Tooltip("Beam thickness at minimum charge, tiles.")]
        [SerializeField, Min(0.05f)] private float widthMin = 0.3f;
        [Tooltip("Beam thickness at full charge, tiles.")]
        [SerializeField, Min(0.05f)] private float widthMax = 0.7f;
        [Tooltip("Recoil speed (tiles/s). 0 = none.")]
        [SerializeField, Min(0f)] private float recoilSpeed = 6f;

        public float Range => range;
        public float WidthFor(float power) => Mathf.Lerp(widthMin, widthMax, power);
        public float RecoilSpeed => recoilSpeed;

        public override AttackMove CreateMove(AttackContext context) => new PierceShotMove(this, context);
    }
}
