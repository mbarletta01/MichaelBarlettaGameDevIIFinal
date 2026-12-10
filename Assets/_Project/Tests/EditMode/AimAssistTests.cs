using System.Collections.Generic;
using GarlicGame.Player;
using NUnit.Framework;
using UnityEngine;

namespace GarlicGame.Tests
{
    /// <summary>AimAssistRules: target pick and bend.</summary>
    public class AimAssistTests
    {
        [Test]
        public void BendsOntoAnEnemyInsideTheCone()
        {
            var enemies = new List<Vector2> { new Vector2(2f, 0.5f) }; // ~14° off a right-facing aim
            Vector2 bent = AimAssistRules.Bend(Vector2.right, enemies, 30f, 3f, 1f, out int picked);
            Assert.AreEqual(0, picked);
            Assert.Less(Vector2.Angle(bent, enemies[0]), 0.5f, "strength 1 = straight at it");
        }

        [Test]
        public void IgnoresEnemiesOutsideAngleOrRange()
        {
            var enemies = new List<Vector2> { new Vector2(0f, 2f), new Vector2(6f, 0f) }; // 90° off; too far
            Vector2 bent = AimAssistRules.Bend(Vector2.right, enemies, 30f, 3f, 1f, out int picked);
            Assert.AreEqual(-1, picked);
            Assert.AreEqual(Vector2.right, bent);
        }

        [Test]
        public void PrefersTheOneOnTheAimLine()
        {
            var enemies = new List<Vector2> { new Vector2(1f, 0.5f), new Vector2(2.5f, 0.05f) }; // close but 27° off vs far but on the line
            AimAssistRules.Bend(Vector2.right, enemies, 30f, 3f, 1f, out int picked);
            Assert.AreEqual(1, picked);
        }

        [Test]
        public void HalfStrengthBendsHalfway()
        {
            var enemies = new List<Vector2> { new Vector2(1f, 1f) * 0.5f }; // 45° off
            Vector2 bent = AimAssistRules.Bend(Vector2.right, enemies, 60f, 3f, 0.5f, out _);
            Assert.AreEqual(22.5f, Vector2.Angle(Vector2.right, bent), 0.1f);
        }
    }
}
