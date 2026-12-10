using GarlicGame.Systems;
using NUnit.Framework;

namespace GarlicGame.Tests
{
    /// <summary>RoomTally: reset per room, summary line carries every count.</summary>
    public class RoomTallyTests
    {
        [Test]
        public void Reset_ClearsCountsAndNamesTheRoom()
        {
            var tally = new RoomTally { HitsTaken = 3, DamageTaken = 12f, Lights = 5, Heavies = 1, Skills = 2, Kills = 4 };
            tally.Reset("PT_02_Fight_A");
            Assert.AreEqual("PT_02_Fight_A", tally.Room);
            Assert.AreEqual(0, tally.HitsTaken + tally.Lights + tally.Heavies + tally.Skills + tally.Kills);
            Assert.AreEqual(0f, tally.DamageTaken);
        }

        [Test]
        public void Summary_HasEveryNumber()
        {
            var tally = new RoomTally();
            tally.Reset("PT_02_Fight_A");
            tally.HitsTaken = 3; tally.DamageTaken = 34f; tally.Lights = 22; tally.Heavies = 1; tally.Skills = 4; tally.Kills = 24;
            string line = tally.Summary(48.24f, 61f, "left");
            StringAssert.Contains("PT_02_Fight_A (left)", line);
            StringAssert.Contains("48.2s game", line);
            StringAssert.Contains("61.0s real", line);
            StringAssert.Contains("3 hits taken (34 damage)", line);
            StringAssert.Contains("22 light / 1 heavy / 4 skills", line);
            StringAssert.Contains("24 kills", line);
        }
    }
}
