using GarlicGame.Systems;
using NUnit.Framework;
using UnityEngine;

namespace GarlicGame.Tests
{
    /// <summary>CameraEffects: holds, punches, zoom -> render resolution.</summary>
    public class CameraEffectsTests
    {
        private readonly object first = new object(), second = new object();

        // Static: reset for the next test.
        [TearDown]
        public void ResetCamera()
        {
            CameraEffects.Release(first, 0f);
            CameraEffects.Release(second, 0f);
            CameraEffects.Tick(10f);
        }

        // ---------- ZoomedReference ----------

        [Test]
        public void NoZoom_KeepsTheReference()
        {
            Assert.AreEqual(new Vector2Int(640, 360), CameraEffects.ZoomedReference(new Vector2Int(640, 360), 1f));
        }

        [Test]
        public void ZoomingIn_RendersFewerPixels_EvenAndSameShape()
        {
            Vector2Int zoomed = CameraEffects.ZoomedReference(new Vector2Int(640, 360), 1.1f);
            Assert.Less(zoomed.y, 360);
            Assert.AreEqual(0, zoomed.x % 2);
            Assert.AreEqual(0, zoomed.y % 2);
            Assert.AreEqual(16f / 9f, (float)zoomed.x / zoomed.y, 0.02f);
        }

        [Test]
        public void ZoomingOut_IsNotAllowed()
        {
            Assert.AreEqual(new Vector2Int(640, 360), CameraEffects.ZoomedReference(new Vector2Int(640, 360), 0.8f));
        }

        // ---------- Holds and punches ----------

        [Test]
        public void Hold_ThenRelease_GoesBackToNormal()
        {
            CameraEffects.SetHold(first, 1.2f, Vector2.right, 0f);
            CameraEffects.Tick(0.016f);
            Assert.AreEqual(1.2f, CameraEffects.Zoom, 0.001f);
            Assert.AreEqual(Vector2.right, CameraEffects.Lean);

            CameraEffects.Release(first, 0f);
            CameraEffects.Tick(0.016f);
            Assert.AreEqual(1f, CameraEffects.Zoom, 0.001f);
            Assert.AreEqual(Vector2.zero, CameraEffects.Lean);
        }

        [Test]
        public void LatestHoldWins_AndReleasingItFallsBack()
        {
            CameraEffects.SetHold(first, 1.1f, Vector2.zero, 0f);
            CameraEffects.SetHold(second, 1.3f, Vector2.zero, 0f);
            CameraEffects.Tick(0.016f);
            Assert.AreEqual(1.3f, CameraEffects.Zoom, 0.001f);

            CameraEffects.Release(second, 0f);
            CameraEffects.Tick(0.016f);
            Assert.AreEqual(1.1f, CameraEffects.Zoom, 0.001f);
        }

        [Test]
        public void Ease_GetsThereGradually()
        {
            CameraEffects.SetHold(first, 1.2f, Vector2.zero, 0.25f);
            CameraEffects.Tick(0.05f);
            Assert.Greater(CameraEffects.Zoom, 1f);
            Assert.Less(CameraEffects.Zoom, 1.2f);
        }

        [Test]
        public void Punch_SpringsBackInItsTime()
        {
            CameraEffects.Punch(0.1f, 0.2f);
            Assert.AreEqual(1.1f, CameraEffects.Zoom, 0.001f);
            CameraEffects.Tick(0.1f);
            Assert.Less(CameraEffects.Zoom, 1.1f);
            CameraEffects.Tick(0.11f);
            Assert.AreEqual(1f, CameraEffects.Zoom, 0.001f);
        }

        [Test]
        public void WeakerPunch_DoesNotCutAStrongerOneShort()
        {
            CameraEffects.Punch(0.1f, 0.2f);
            CameraEffects.Punch(0.02f, 0.2f);
            Assert.AreEqual(1.1f, CameraEffects.Zoom, 0.001f);
        }
    }
}
