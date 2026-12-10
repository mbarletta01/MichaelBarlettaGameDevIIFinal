using System.Collections.Generic;
using GarlicGame.World;
using NUnit.Framework;

namespace GarlicGame.Tests
{
    /// <summary>WaveSchedule: when each wave of a room fight comes in.</summary>
    public class WaveScheduleTests
    {
        private static WaveSchedule Make(params (int size, int startWhenLeft, float delay)[] waves)
        {
            var list = new List<WaveSchedule.Wave>();
            foreach (var w in waves) list.Add(new WaveSchedule.Wave { Size = w.size, StartWhenLeft = w.startWhenLeft, Delay = w.delay });
            return new WaveSchedule(list);
        }

        [Test]
        public void FirstWaveStartsWithTheFight()
        {
            WaveSchedule s = Make((3, 0, 0f), (2, 0, 1f));
            Assert.AreEqual(0, s.Begin());
            Assert.AreEqual(1, s.Started);
            Assert.AreEqual(3, s.EnemiesStarted);
        }

        [Test]
        public void NextWaveWaitsForTheLastEnemyThenTheDelay()
        {
            WaveSchedule s = Make((3, 0, 0f), (2, 0, 1f));
            s.Begin();
            Assert.AreEqual(-1, s.Tick(2, 5f), "one still up");
            Assert.AreEqual(-1, s.Tick(3, 0.5f), "all down, delay running");
            Assert.AreEqual(1, s.Tick(3, 0.6f));
            Assert.IsTrue(s.AllStarted);
            Assert.AreEqual(5, s.EnemiesStarted);
        }

        [Test]
        public void StartWhenLeftOverlapsWaves()
        {
            WaveSchedule s = Make((4, 0, 0f), (2, 2, 0f));
            s.Begin();
            Assert.AreEqual(-1, s.Tick(1, 0.1f), "3 up");
            Assert.AreEqual(1, s.Tick(2, 0.1f), "2 up: next comes in");
        }

        [Test]
        public void EmptyFirstWaveRollsStraightIntoTheNext()
        {
            WaveSchedule s = Make((0, 0, 0f), (3, 0, 0.5f));
            s.Begin();
            Assert.AreEqual(-1, s.Tick(0, 0.3f));
            Assert.AreEqual(1, s.Tick(0, 0.3f));
        }

        [Test]
        public void SplitsCountAsStillUp()
        {
            WaveSchedule s = Make((1, 0, 0f), (1, 0, 0f));
            s.Begin();
            s.AddToStarted(2); // the one enemy split into two more
            Assert.AreEqual(-1, s.Tick(1, 0.1f), "two halves still up");
            Assert.AreEqual(1, s.Tick(3, 0.1f));
        }

        [Test]
        public void NothingBeforeBegin()
        {
            WaveSchedule s = Make((1, 0, 0f), (1, 0, 0f));
            Assert.AreEqual(-1, s.Tick(5, 1f));
            Assert.AreEqual(0, s.Started);
        }
    }
}
