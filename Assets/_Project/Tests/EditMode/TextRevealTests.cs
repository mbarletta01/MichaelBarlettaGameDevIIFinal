using GarlicGame.Systems;
using NUnit.Framework;

namespace GarlicGame.Tests
{
    /// <summary>TextReveal: letters per second, punctuation pauses, finish on a press.</summary>
    public class TextRevealTests
    {
        [Test]
        public void ShowsLettersAtTheSpeed()
        {
            var reveal = new TextReveal();
            reveal.Start("abcdefghij");
            reveal.Tick(0.45f, 10f, 0f, 0f); // first letter at once, then one every 0.1 s: 0, .1, .2, .3, .4
            Assert.AreEqual(5, reveal.Visible);
            Assert.IsFalse(reveal.IsDone);
        }

        [Test]
        public void WaitsAfterASentence()
        {
            var reveal = new TextReveal();
            reveal.Start("Hi. Yo");
            reveal.Tick(0.25f, 10f, 0.5f, 0f); // "H", "i", "." then a 0.5 s breath
            Assert.AreEqual(3, reveal.Visible);
            reveal.Tick(0.3f, 10f, 0.5f, 0f);
            Assert.AreEqual(3, reveal.Visible, "still breathing");
            reveal.Tick(0.3f, 10f, 0.5f, 0f);
            Assert.Greater(reveal.Visible, 3, "carries on after the pause");
        }

        [Test]
        public void FinishShowsEverything()
        {
            var reveal = new TextReveal();
            reveal.Start("A long line of text.");
            reveal.Tick(0.05f, 10f, 0f, 0f);
            reveal.Finish();
            Assert.IsTrue(reveal.IsDone);
            Assert.AreEqual(0, reveal.Tick(1f, 10f, 0f, 0f));
        }

        [Test]
        public void ZeroSpeedOrInstantIsAllAtOnce()
        {
            var reveal = new TextReveal();
            reveal.Start("Hello");
            reveal.Tick(0.01f, 0f, 0f, 0f);
            Assert.IsTrue(reveal.IsDone);
            reveal.Start("Again", instant: true);
            Assert.IsTrue(reveal.IsDone);
        }

        [Test]
        public void PunctuationPauses()
        {
            Assert.AreEqual(0.4f, TextReveal.PauseAfter('?', 0.4f, 0.1f));
            Assert.AreEqual(0.1f, TextReveal.PauseAfter(',', 0.4f, 0.1f));
            Assert.AreEqual(0f, TextReveal.PauseAfter('a', 0.4f, 0.1f));
        }
    }
}
