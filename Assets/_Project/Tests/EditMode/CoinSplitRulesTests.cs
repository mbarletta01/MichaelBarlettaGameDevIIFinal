using System.Collections.Generic;
using System.Linq;
using GarlicGame.Data;
using NUnit.Framework;

namespace GarlicGame.Tests
{
    /// <summary>CoinSplitRules: largest first, capped, always the full total.</summary>
    public class CoinSplitRulesTests
    {
        private static readonly int[] Values = { 1, 5, 20 };

        private static List<int> Split(int total, int max = 8, int[] values = null)
        {
            var pieces = new List<int>();
            CoinSplitRules.Split(total, values ?? Values, max, pieces);
            return pieces;
        }

        [Test]
        public void LargestFirst()
        {
            CollectionAssert.AreEqual(new[] { 20, 5, 1, 1 }, Split(27));
        }

        [Test]
        public void AlwaysSumsToTotal()
        {
            for (int total = 0; total <= 400; total++)
            {
                for (int max = 1; max <= 10; max++)
                {
                    List<int> pieces = Split(total, max);
                    Assert.AreEqual(total, pieces.Sum(), $"total {total}, max {max}");
                    Assert.LessOrEqual(pieces.Count, max);
                }
            }
        }

        [Test]
        public void CapReached_RestGoesOnFirstPiece()
        {
            CollectionAssert.AreEqual(new[] { 7, 1, 1 }, Split(9, max: 3));
            CollectionAssert.AreEqual(new[] { 60 }, Split(60, max: 1));
        }

        [Test]
        public void ZeroOrLess_NoPieces()
        {
            Assert.IsEmpty(Split(0));
            Assert.IsEmpty(Split(-5));
        }

        [Test]
        public void ValuesInAnyOrder_SameResult()
        {
            CollectionAssert.AreEqual(Split(46), Split(46, values: new[] { 20, 1, 5 }));
        }

        [Test]
        public void NoPieceSmallEnough_OnePieceOfTheTotal()
        {
            CollectionAssert.AreEqual(new[] { 3 }, Split(3, values: new[] { 5, 20 }));
        }

        [Test]
        public void NoValues_OnePiece()
        {
            CollectionAssert.AreEqual(new[] { 12 }, Split(12, values: new int[0]));
        }
    }
}
