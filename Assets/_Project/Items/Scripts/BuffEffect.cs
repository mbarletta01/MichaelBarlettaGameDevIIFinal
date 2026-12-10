using GarlicGame.Combat;
using GarlicGame.Systems;
using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>Item effect: start (or refresh) a timed buff on the user. No BuffReceiver = does nothing.</summary>
    [CreateAssetMenu(fileName = "Effect_Buff", menuName = "GarlicGame/Items/Effects/Buff")]
    public class BuffEffect : ItemEffect
    {
        [SerializeField] private BuffDefinition buff;

        public BuffDefinition Buff => buff;

        public override bool Apply(IInteractor user)
        {
            if (buff == null || user?.GameObject == null) return false;
            if (!user.GameObject.TryGetComponent(out BuffReceiver receiver)) return false;
            receiver.Apply(buff);
            return true;
        }

        public override string Describe() => buff != null ? buff.Describe() : "Nothing (no buff set)";
    }
}
