using System.Collections.Generic;
using GarlicGame.Player;
using NUnit.Framework;

namespace GarlicGame.Tests
{
    /// <summary>LoadoutRules: equipping into slots, restoring from a save.</summary>
    public class LoadoutRulesTests
    {
        private class Ability
        {
            public readonly string Id;
            public Ability(string id) => Id = id;
        }

        private readonly Ability gather = new Ability("gather"), pinball = new Ability("pinball"), spin = new Ability("spin");

        [Test]
        public void Equip_PutsItInTheSlot_ReplacingWhatWasThere()
        {
            var slots = new[] { gather, pinball };
            Assert.IsTrue(LoadoutRules.Equip(slots, spin, 1));
            CollectionAssert.AreEqual(new[] { gather, spin }, slots);
        }

        [Test]
        public void Equip_AlreadyInTheOtherSlot_Swaps()
        {
            var slots = new[] { gather, pinball };
            LoadoutRules.Equip(slots, gather, 1);
            CollectionAssert.AreEqual(new[] { pinball, gather }, slots);
        }

        [Test]
        public void Equip_IntoAnEmptySlot_FromTheOther_LeavesItEmpty()
        {
            var slots = new[] { gather, null };
            LoadoutRules.Equip(slots, gather, 1);
            CollectionAssert.AreEqual(new[] { null, gather }, slots);
        }

        [Test]
        public void Equip_OutOfRange_DoesNothing()
        {
            var slots = new[] { gather, pinball };
            Assert.IsFalse(LoadoutRules.Equip(slots, spin, 2));
            CollectionAssert.AreEqual(new[] { gather, pinball }, slots);
        }

        [Test]
        public void Restore_NoSave_UsesTheStartingSlots()
        {
            Ability[] slots = LoadoutRules.Restore(null, All, a => a.Id, new[] { gather, pinball }, 2);
            CollectionAssert.AreEqual(new[] { gather, pinball }, slots);
        }

        [Test]
        public void Restore_Saved_UsesTheSave_UnknownIdsBecomeEmpty()
        {
            Ability[] slots = LoadoutRules.Restore(new List<string> { "spin", "removed_ability" }, All, a => a.Id,
                new[] { gather, pinball }, 2);
            CollectionAssert.AreEqual(new[] { spin, null }, slots);
        }

        [Test]
        public void Restore_NeverTheSameAbilityTwice()
        {
            Ability[] slots = LoadoutRules.Restore(new List<string> { "spin", "spin" }, All, a => a.Id, null, 2);
            CollectionAssert.AreEqual(new[] { spin, null }, slots);
        }

        private IReadOnlyList<Ability> All => new[] { gather, pinball, spin };
    }
}
