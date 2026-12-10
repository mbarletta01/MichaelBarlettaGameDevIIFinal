using GarlicGame.Data;
using GarlicGame.Systems;
using NUnit.Framework;

namespace GarlicGame.Tests
{
    /// <summary>InventoryModel: stacking, capacity, removing, room checks.</summary>
    public class InventoryTests
    {
        private TestAssets assets;
        private ItemDefinition potion;  // stacks to 5
        private ItemDefinition rock;

        [SetUp]
        public void SetUp()
        {
            assets = new TestAssets();
            potion = assets.Item("Potion", maxStack: 5);
            rock = assets.Item("Rock");
        }

        [TearDown]
        public void TearDown() => assets.DestroyAll();

        [Test]
        public void Add_FillsStacksThenNewSlots()
        {
            var bag = new InventoryModel(10);
            Assert.AreEqual(0, bag.Add(potion, 12));
            Assert.AreEqual(3, bag.Slots.Count);
            Assert.AreEqual(5, bag.Slots[0].Count);
            Assert.AreEqual(5, bag.Slots[1].Count);
            Assert.AreEqual(2, bag.Slots[2].Count);
            Assert.AreEqual(12, bag.CountOf(potion));
        }

        [Test]
        public void Add_TopsUpExistingStackFirst()
        {
            var bag = new InventoryModel(10);
            bag.Add(potion, 3);
            bag.Add(potion, 2);
            Assert.AreEqual(1, bag.Slots.Count);
            Assert.AreEqual(5, bag.Slots[0].Count);
        }

        [Test]
        public void Add_WhenFull_ReturnsWhatDidNotFit()
        {
            var bag = new InventoryModel(1);
            Assert.AreEqual(2, bag.Add(potion, 7));
            Assert.AreEqual(5, bag.CountOf(potion));
            Assert.IsTrue(bag.IsFull);
        }

        [Test]
        public void Remove_TakesAcrossStacks()
        {
            var bag = new InventoryModel(10);
            bag.Add(potion, 7); // 5 + 2
            Assert.IsTrue(bag.Remove(potion, 6));
            Assert.AreEqual(1, bag.CountOf(potion));
            Assert.AreEqual(1, bag.Slots.Count);
        }

        [Test]
        public void Remove_NotEnough_ChangesNothing()
        {
            var bag = new InventoryModel(10);
            bag.Add(potion, 3);
            Assert.IsFalse(bag.Remove(potion, 4));
            Assert.AreEqual(3, bag.CountOf(potion));
        }

        [Test]
        public void HasRoomFor_CountsStackSpaceAndEmptySlots()
        {
            var bag = new InventoryModel(2);
            bag.Add(potion, 3);                     // slot 1: 3/5, slot 2 empty
            Assert.IsTrue(bag.HasRoomFor(potion, 7));   // 2 in the stack + 5 in the empty slot
            Assert.IsFalse(bag.HasRoomFor(potion, 8));
            Assert.IsTrue(bag.HasRoomFor(rock, 99));
        }

        [Test]
        public void Changed_FiresOncePerChange_AndNotForNoOps()
        {
            var bag = new InventoryModel(1);
            int fired = 0;
            bag.Changed += () => fired++;

            bag.Add(potion, 12); // partly fits: one change
            bag.Add(rock, 1);    // nothing fits: no change
            bag.Remove(potion, 99); // not enough: no change
            Assert.AreEqual(1, fired);
        }
    }
}
