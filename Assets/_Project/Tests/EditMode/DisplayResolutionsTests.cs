using System.Collections.Generic;
using GarlicGame.Systems;
using NUnit.Framework;
using UnityEngine;

namespace GarlicGame.Tests
{
    /// <summary>DisplayResolutions: which window sizes Options offers.</summary>
    public class DisplayResolutionsTests
    {
        private static readonly Vector2Int Base = new Vector2Int(640, 360);

        [Test]
        public void SkipsTheMonitorSizeItself()
        {
            List<Vector2Int> sizes = DisplayResolutions.WindowSizes(new Vector2Int(1920, 1080), Base);
            CollectionAssert.AreEqual(new[] { new Vector2Int(1280, 720), new Vector2Int(640, 360) }, sizes);
        }

        [Test]
        public void OnlyWholeMultiplesThatFit()
        {
            List<Vector2Int> sizes = DisplayResolutions.WindowSizes(new Vector2Int(2560, 1600), Base); // 16:10
            CollectionAssert.AreEqual(new[] { new Vector2Int(2560, 1440), new Vector2Int(1920, 1080),
                new Vector2Int(1280, 720), new Vector2Int(640, 360) }, sizes);
        }

        [Test]
        public void TinyMonitorStillGetsOneSize()
        {
            List<Vector2Int> sizes = DisplayResolutions.WindowSizes(new Vector2Int(640, 360), Base);
            CollectionAssert.AreEqual(new[] { Base }, sizes);
        }

        [Test]
        public void UnsetOrNoLongerFittingPicksTheLargest()
        {
            List<Vector2Int> sizes = DisplayResolutions.WindowSizes(new Vector2Int(1920, 1080), Base);
            Assert.AreEqual(new Vector2Int(1280, 720), DisplayResolutions.Resolve(Vector2Int.zero, sizes));
            Assert.AreEqual(new Vector2Int(1280, 720), DisplayResolutions.Resolve(new Vector2Int(2560, 1440), sizes));
            Assert.AreEqual(Base, DisplayResolutions.Resolve(Base, sizes));
        }

        [Test]
        public void NextStepsDownThenWraps()
        {
            List<Vector2Int> sizes = DisplayResolutions.WindowSizes(new Vector2Int(1920, 1080), Base);
            Assert.AreEqual(Base, DisplayResolutions.Next(new Vector2Int(1280, 720), sizes));
            Assert.AreEqual(new Vector2Int(1280, 720), DisplayResolutions.Next(Base, sizes));
        }
    }
}
