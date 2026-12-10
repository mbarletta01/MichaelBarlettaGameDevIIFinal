using GarlicGame.Combat;
using NUnit.Framework;
using UnityEngine;

namespace GarlicGame.Tests
{
    /// <summary>HoldFire: who asks enemies not to start attacks, and the grace after.</summary>
    public class HoldFireTests
    {
        private GameObject player, partner;
        private readonly object chain = new object(), otherSkill = new object();

        [SetUp]
        public void SetUp()
        {
            player = new GameObject("Player");
            partner = new GameObject("Partner");
        }

        [TearDown]
        public void TearDown()
        {
            HoldFire.End(player.transform, chain, 0f);
            HoldFire.End(player.transform, otherSkill, 0f);
            Object.DestroyImmediate(player);
            Object.DestroyImmediate(partner);
        }

        [Test]
        public void Asked_WhileTheChainRuns_OnlyForThatPlayer()
        {
            HoldFire.Begin(player.transform, chain);
            Assert.IsTrue(HoldFire.IsAsked(player.transform, 0.5f, 10f));
            Assert.IsFalse(HoldFire.IsAsked(partner.transform, 0.5f, 10f), "co-op partner is still fair game");
        }

        [Test]
        public void Grace_KeepsHoldingAfterTheEnd_ThenLetsGo()
        {
            HoldFire.Begin(player.transform, chain);
            HoldFire.End(player.transform, chain, 10f);
            Assert.IsTrue(HoldFire.IsAsked(player.transform, 0.5f, 10.4f));
            Assert.IsFalse(HoldFire.IsAsked(player.transform, 0.5f, 10.6f));
            Assert.IsFalse(HoldFire.IsAsked(player.transform, 0f, 10f), "no grace: attack the moment it ends");
        }

        [Test]
        public void TwoAskers_HoldUntilBothAreDone()
        {
            HoldFire.Begin(player.transform, chain);
            HoldFire.Begin(player.transform, otherSkill);
            HoldFire.End(player.transform, chain, 10f);
            Assert.IsTrue(HoldFire.IsAsked(player.transform, 0f, 20f));
            HoldFire.End(player.transform, otherSkill, 20f);
            Assert.IsFalse(HoldFire.IsAsked(player.transform, 0f, 20f));
        }

        [Test]
        public void EndingTwice_IsHarmless()
        {
            HoldFire.Begin(player.transform, chain);
            HoldFire.End(player.transform, chain, 10f);
            HoldFire.End(player.transform, chain, 50f); // late second end mustn't restart the grace
            Assert.IsFalse(HoldFire.IsAsked(player.transform, 0.5f, 11f));
        }
    }
}
