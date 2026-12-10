using GarlicGame.Systems;
using NUnit.Framework;
using UnityEngine;

namespace GarlicGame.Tests
{
    /// <summary>Layer constants match Project Settings > Tags and Layers.</summary>
    public class LayerSetupTests
    {
        [TestCase(PhysicsLayers.World, "World")]
        [TestCase(PhysicsLayers.Player, "Player")]
        [TestCase(PhysicsLayers.Enemy, "Enemy")]
        [TestCase(PhysicsLayers.NPC, "NPC")]
        [TestCase(PhysicsLayers.Projectile, "Projectile")]
        [TestCase(PhysicsLayers.Pickup, "Pickup")]
        [TestCase(PhysicsLayers.Sensor, "Sensor")]
        public void PhysicsLayer_HasItsName(int layer, string name)
        {
            Assert.AreEqual(name, LayerMask.LayerToName(layer));
        }

        // Collision matrix: pairs that no longer touch.
        [TestCase(PhysicsLayers.Sensor, PhysicsLayers.Enemy)]
        [TestCase(PhysicsLayers.Sensor, PhysicsLayers.Sensor)]
        [TestCase(PhysicsLayers.Sensor, PhysicsLayers.World)]
        [TestCase(PhysicsLayers.Sensor, PhysicsLayers.NPC)]
        [TestCase(PhysicsLayers.Sensor, PhysicsLayers.Pickup)]
        [TestCase(PhysicsLayers.Sensor, PhysicsLayers.Projectile)]
        [TestCase(PhysicsLayers.Pickup, PhysicsLayers.NPC)]
        [TestCase(PhysicsLayers.Pickup, PhysicsLayers.Pickup)]
        [TestCase(PhysicsLayers.Pickup, PhysicsLayers.Enemy)]
        public void CollisionMatrix_PairIsOff(int a, int b)
        {
            Assert.IsTrue(Physics2D.GetIgnoreLayerCollision(a, b),
                $"{LayerMask.LayerToName(a)} x {LayerMask.LayerToName(b)} should not touch");
        }

        // Movement, body bumps, pickups, encounters, the Charger's wall bounce.
        [TestCase(PhysicsLayers.Player, PhysicsLayers.World)]
        [TestCase(PhysicsLayers.Player, PhysicsLayers.Enemy)]
        [TestCase(PhysicsLayers.Player, PhysicsLayers.NPC)]
        [TestCase(PhysicsLayers.Player, PhysicsLayers.Pickup)]
        [TestCase(PhysicsLayers.Player, PhysicsLayers.Sensor)]
        [TestCase(PhysicsLayers.Enemy, PhysicsLayers.World)]
        [TestCase(PhysicsLayers.Enemy, PhysicsLayers.Enemy)]
        [TestCase(PhysicsLayers.Enemy, PhysicsLayers.NPC)]
        public void CollisionMatrix_PairIsOn(int a, int b)
        {
            Assert.IsFalse(Physics2D.GetIgnoreLayerCollision(a, b),
                $"{LayerMask.LayerToName(a)} x {LayerMask.LayerToName(b)} must still touch");
        }

        [Test]
        public void Mask_HoldsExactlyTheListedLayers()
        {
            LayerMask mask = PhysicsLayers.Mask(PhysicsLayers.Player, PhysicsLayers.Enemy);
            Assert.AreEqual((1 << PhysicsLayers.Player) | (1 << PhysicsLayers.Enemy), mask.value);
        }

        [Test]
        public void AllExcept_DropsOnlyTheListedLayers()
        {
            LayerMask mask = PhysicsLayers.AllExcept(PhysicsLayers.Sensor, PhysicsLayers.Projectile);
            Assert.AreEqual(0, mask.value & (1 << PhysicsLayers.Sensor), "Sensor");
            Assert.AreEqual(0, mask.value & (1 << PhysicsLayers.Projectile), "Projectile");
            Assert.AreNotEqual(0, mask.value & (1 << PhysicsLayers.Enemy), "Enemy");
            Assert.AreNotEqual(0, mask.value & (1 << PhysicsLayers.Default), "Default");
        }

        [Test]
        public void SortingLayers_AreInDrawOrder()
        {
            string[] expected =
            {
                "Default", SortingLayers.GroundName, SortingLayers.GroundDetailName, SortingLayers.WorldName,
                SortingLayers.OverheadName, SortingLayers.EffectsName,
            };
            SortingLayer[] layers = SortingLayer.layers;
            Assert.AreEqual(expected.Length, layers.Length, "sorting layer count");
            for (int i = 0; i < expected.Length; i++)
                Assert.AreEqual(expected[i], layers[i].name, $"sorting layer {i}");
        }

        [Test]
        public void SortingLayerIds_Resolve()
        {
            Assert.AreNotEqual(0, SortingLayers.Ground);
            Assert.AreNotEqual(0, SortingLayers.GroundDetail);
            Assert.AreNotEqual(0, SortingLayers.World);
            Assert.AreNotEqual(0, SortingLayers.Overhead);
            Assert.AreNotEqual(0, SortingLayers.Effects);
        }
    }
}
