using System.Collections.Generic;
using GarlicGame.Data;
using GarlicGame.Systems;
using GarlicGame.Weapons;
using NUnit.Framework;
using UnityEditor;

namespace GarlicGame.Tests
{
    /// <summary>Elements: owned, set / clear, what a weapon hit carries, per-player choices.</summary>
    public class WeaponElementTests
    {
        private TestAssets assets;
        private DamageType fireType, plainType;
        private DamageOverTimeConfig burn, moveDot;
        private ElementDefinition fire, cold;
        private WeaponDefinition sword;
        private SwingMoveSettings typedMove, plainMove;

        [SetUp]
        public void Make()
        {
            assets = new TestAssets();
            fireType = assets.Make<DamageType>("Fire");
            plainType = assets.Make<DamageType>("Slash");
            burn = assets.Dot(2f, 0.5f, 2f, 3);
            moveDot = assets.Dot(1f, 0.5f, 1f);
            fire = Element("Fire", fireType, burn);
            cold = Element("Cold", null, null);
            sword = assets.Make<WeaponDefinition>("Sword");
            plainMove = assets.Make<SwingMoveSettings>("Plain");
            typedMove = assets.Make<SwingMoveSettings>("Typed");
            var so = new SerializedObject(typedMove);
            so.FindProperty("damageType").objectReferenceValue = plainType;
            so.FindProperty("onHitDamageOverTime").objectReferenceValue = moveDot;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown] public void Clean() => assets.DestroyAll();

        private ElementDefinition Element(string name, DamageType type, DamageOverTimeConfig dot)
        {
            var element = assets.Make<ElementDefinition>(name);
            var so = new SerializedObject(element);
            so.FindProperty("damageType").objectReferenceValue = type;
            so.FindProperty("onHitDamageOverTime").objectReferenceValue = dot;
            so.FindProperty("isKeyItem").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            return element;
        }

        [Test]
        public void Owned_FromBag_OnceEach_InOrder()
        {
            var bag = new List<ItemStack>
            {
                new ItemStack(sword, 1), new ItemStack(cold, 1), new ItemStack(fire, 1), new ItemStack(cold, 1),
            };
            List<ElementDefinition> owned = WeaponElementRules.Owned(bag);
            CollectionAssert.AreEqual(new[] { cold, fire }, owned);
            Assert.AreEqual(0, WeaponElementRules.Owned(null).Count);
        }

        [Test]
        public void CanSet_OwnedOrNone()
        {
            var owned = new List<ElementDefinition> { fire };
            Assert.IsTrue(WeaponElementRules.CanSet(owned, fire));
            Assert.IsTrue(WeaponElementRules.CanSet(owned, null));
            Assert.IsFalse(WeaponElementRules.CanSet(owned, cold));
        }

        [Test]
        public void Next_CyclesNoneThroughOwnedBackToNone()
        {
            var owned = new List<ElementDefinition> { fire, cold };
            Assert.AreEqual(fire, WeaponElementRules.Next(owned, null));
            Assert.AreEqual(cold, WeaponElementRules.Next(owned, fire));
            Assert.IsNull(WeaponElementRules.Next(owned, cold));
            Assert.IsNull(WeaponElementRules.Next(new List<ElementDefinition>(), null));
        }

        [Test]
        public void Hit_NoElement_KeepsMoveTypeAndStatus()
        {
            Assert.AreEqual(plainType, WeaponElementRules.TypeFor(typedMove, null));
            Assert.AreEqual(moveDot, WeaponElementRules.StatusFor(typedMove, null));
            Assert.IsNull(WeaponElementRules.TypeFor(plainMove, null));
        }

        [Test]
        public void Hit_WithElement_OverridesTypeAndStatus()
        {
            Assert.AreEqual(fireType, WeaponElementRules.TypeFor(typedMove, fire));
            Assert.AreEqual(burn, WeaponElementRules.StatusFor(typedMove, fire));
        }

        [Test]
        public void Hit_ElementWithoutStatus_StillOverridesMoveStatus()
        {
            // "Overrides while set": an element with no status removes the move's own.
            Assert.IsNull(WeaponElementRules.StatusFor(typedMove, cold));
            Assert.IsNull(WeaponElementRules.TypeFor(typedMove, cold));
        }

        [Test]
        public void Choices_PerPlayer_SameWeaponDifferentElements()
        {
            var playerOne = new WeaponElementChoices();
            var playerTwo = new WeaponElementChoices();
            Assert.IsTrue(playerOne.Set(sword, fire));
            Assert.IsTrue(playerTwo.Set(sword, cold));
            Assert.AreEqual(fire, playerOne.Of(sword));
            Assert.AreEqual(cold, playerTwo.Of(sword));

            Assert.IsTrue(playerOne.Set(sword, null), "clearing is a change");
            Assert.IsNull(playerOne.Of(sword));
            Assert.AreEqual(cold, playerTwo.Of(sword), "player two keeps theirs");
            Assert.IsFalse(playerTwo.Set(sword, cold), "same again = no change");
        }

        [Test]
        public void Element_ColourFromDamageType()
        {
            var so = new SerializedObject(fireType);
            so.FindProperty("color").colorValue = UnityEngine.Color.red;
            so.ApplyModifiedPropertiesWithoutUndo();
            Assert.AreEqual(UnityEngine.Color.red, fire.Color);
            Assert.IsFalse(fire.CanBeTraded);
        }
    }
}
