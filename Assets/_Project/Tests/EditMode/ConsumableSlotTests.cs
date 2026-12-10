using GarlicGame.Systems;
using NUnit.Framework;

namespace GarlicGame.Tests
{
    /// <summary>ConsumableSlotRules: what can go on the button, what the square shows, when a press uses one.</summary>
    public class ConsumableSlotTests
    {
        [Test]
        public void OnlyUsedUpUsableItems()
        {
            Assert.IsTrue(ConsumableSlotRules.CanAssign(canUse: true, usedUpOnUse: true));   // heal, brew
            Assert.IsFalse(ConsumableSlotRules.CanAssign(canUse: true, usedUpOnUse: false)); // weapon (equip)
            Assert.IsFalse(ConsumableSlotRules.CanAssign(canUse: false, usedUpOnUse: true)); // ingredient
        }

        [Test]
        public void Look_EmptyReadyOrOutOfStock()
        {
            Assert.AreEqual(ConsumableSlotRules.Look.Empty, ConsumableSlotRules.LookFor(false, 0));
            Assert.AreEqual(ConsumableSlotRules.Look.Empty, ConsumableSlotRules.LookFor(false, 3));
            Assert.AreEqual(ConsumableSlotRules.Look.Ready, ConsumableSlotRules.LookFor(true, 2));
            Assert.AreEqual(ConsumableSlotRules.Look.OutOfStock, ConsumableSlotRules.LookFor(true, 0));
        }

        [Test]
        public void AtZero_StaysAssigned_PressDoesNothing_UntilRefilled()
        {
            Assert.IsFalse(ConsumableSlotRules.PressUses(true, 0));
            Assert.IsTrue(ConsumableSlotRules.PressUses(true, 1)); // picked one up: works again
            Assert.IsFalse(ConsumableSlotRules.PressUses(false, 5));
        }
    }
}
