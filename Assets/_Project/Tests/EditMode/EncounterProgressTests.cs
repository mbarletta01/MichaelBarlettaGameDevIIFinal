using GarlicGame.World;
using NUnit.Framework;

namespace GarlicGame.Tests
{
    /// <summary>EncounterProgress: when a room counts as cleared.</summary>
    public class EncounterProgressTests
    {
        [Test]
        public void NotClearedUntilEveryEnemyIsDown()
        {
            var p = new EncounterProgress();
            p.Begin(3, 0f);
            p.SetDefeated(2, 0f);
            Assert.AreEqual(EncounterStage.Fighting, p.Stage);
            Assert.AreEqual(1, p.Left);
            Assert.IsFalse(p.Tick(1f));
        }

        [Test]
        public void ClearsAfterTheDelay()
        {
            var p = new EncounterProgress();
            p.Begin(2, 0.8f);
            p.SetDefeated(2, 0.8f);
            Assert.AreEqual(EncounterStage.Clearing, p.Stage);
            Assert.IsFalse(p.Tick(0.5f));
            Assert.IsTrue(p.Tick(0.5f));
            Assert.AreEqual(EncounterStage.Cleared, p.Stage);
            Assert.IsFalse(p.Tick(1f), "reports cleared once, not every step");
        }

        [Test]
        public void DefeatedNeverGoesBackDown()
        {
            // A respawning enemy coming back mustn't un-count it.
            var p = new EncounterProgress();
            p.Begin(3, 0f);
            p.SetDefeated(2, 0f);
            p.SetDefeated(1, 0f);
            Assert.AreEqual(2, p.Defeated);
        }

        [Test]
        public void EmptyRoomStillClears()
        {
            var p = new EncounterProgress();
            p.Begin(0, 0f);
            Assert.IsTrue(p.Tick(0.02f));
        }

        [Test]
        public void NothingHappensBeforeItStarts()
        {
            var p = new EncounterProgress();
            p.SetDefeated(5, 0f);
            Assert.AreEqual(EncounterStage.Waiting, p.Stage);
            Assert.IsFalse(p.Tick(1f));
        }

        [Test]
        public void SplitHalvesKeepTheRoomOpen()
        {
            // Last enemy splits as it dies: its halves must be beaten too.
            var p = new EncounterProgress();
            p.Begin(1, 0f);
            p.AddEnemies(2);
            p.SetDefeated(1, 0f);
            Assert.AreEqual(EncounterStage.Fighting, p.Stage);
            Assert.AreEqual(2, p.Left);
            p.SetDefeated(3, 0f);
            Assert.AreEqual(EncounterStage.Clearing, p.Stage);
        }

        [Test]
        public void JoiningDuringTheClearPauseReopensTheFight()
        {
            var p = new EncounterProgress();
            p.Begin(1, 1f);
            p.SetDefeated(1, 1f);
            p.AddEnemies(1);
            Assert.AreEqual(EncounterStage.Fighting, p.Stage);
            Assert.IsFalse(p.Tick(2f));
        }

        [Test]
        public void JoiningAClearedRoomChangesNothing()
        {
            var p = new EncounterProgress();
            p.MarkCleared();
            p.AddEnemies(2);
            Assert.AreEqual(EncounterStage.Cleared, p.Stage);
        }

        [Test]
        public void RememberedClearSkipsTheFight()
        {
            var p = new EncounterProgress();
            p.MarkCleared();
            p.Begin(3, 0f);
            Assert.AreEqual(EncounterStage.Cleared, p.Stage);
        }
    }
}
