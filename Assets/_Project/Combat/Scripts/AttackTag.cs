using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// Which attack a hit came from. One asset per tag, carried on every HitInfo.
    /// Skills: Ricochet, Pinball, Spin. Weapons tag what they can do, not which weapon: Smash, Cut, Pierce, Lash.
    /// Combat ignores it; world objects filter on it. The asset name is the identity.
    /// </summary>
    [CreateAssetMenu(fileName = "AttackTag", menuName = "GarlicGame/Combat/Attack Tag")]
    public class AttackTag : ScriptableObject
    {
    }
}
