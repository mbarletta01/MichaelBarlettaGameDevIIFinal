using GarlicGame.Data;
using GarlicGame.UI;
using NUnit.Framework;

namespace GarlicGame.Tests
{
    /// <summary>ButtonBadgeRules (badge text per pad / key) and SlotTag (2-letter placeholders).</summary>
    public class ButtonBadgeTests
    {
        [Test]
        public void PadStyle_FromLayoutName()
        {
            Assert.AreEqual(PadStyle.PlayStation, ButtonBadgeRules.StyleOf("DualSenseGamepadHID"));
            Assert.AreEqual(PadStyle.PlayStation, ButtonBadgeRules.StyleOf("DualShock4GamepadHID"));
            Assert.AreEqual(PadStyle.Nintendo, ButtonBadgeRules.StyleOf("SwitchProControllerHID"));
            Assert.AreEqual(PadStyle.Xbox, ButtonBadgeRules.StyleOf("XInputControllerWindows"));
            Assert.AreEqual(PadStyle.Xbox, ButtonBadgeRules.StyleOf(null));
        }

        [Test]
        public void ControlName_FromAnyLayoutPath()
        {
            Assert.AreEqual("buttonEast", ButtonBadgeRules.ControlName("<Gamepad>/buttonEast"));
            Assert.AreEqual("buttonEast", ButtonBadgeRules.ControlName("<DualSenseGamepadHID>/buttonEast"));
            Assert.AreEqual("dpad/up", ButtonBadgeRules.ControlName("<Gamepad>/dpad/up"));
        }

        [Test]
        public void PadText_FollowsThePadBrand()
        {
            Assert.AreEqual("LB", ButtonBadgeRules.PadText("leftShoulder", PadStyle.Xbox));
            Assert.AreEqual("L1", ButtonBadgeRules.PadText("leftShoulder", PadStyle.PlayStation));
            Assert.AreEqual("B", ButtonBadgeRules.PadText("buttonEast", PadStyle.Xbox));
            Assert.AreEqual("○", ButtonBadgeRules.PadText("buttonEast", PadStyle.PlayStation));
            Assert.AreEqual("Y", ButtonBadgeRules.PadText("buttonNorth", PadStyle.Xbox));
            Assert.AreEqual("RT", ButtonBadgeRules.PadText("rightTrigger", PadStyle.Xbox));
            Assert.AreEqual("R2", ButtonBadgeRules.PadText("rightTrigger", PadStyle.PlayStation));
        }

        [Test]
        public void KeyText_ShortForBadges()
        {
            Assert.AreEqual("F", ButtonBadgeRules.KeyText("F"));
            Assert.AreEqual("Shift", ButtonBadgeRules.KeyText("Left Shift"));
            Assert.AreEqual("RMB", ButtonBadgeRules.KeyText("Right Button"));
            Assert.AreEqual("", ButtonBadgeRules.KeyText(null));
        }

        [Test]
        public void SlotTag_SetTagWins_CutToTwo()
        {
            Assert.AreEqual("GA", SlotTag.For("ga", "Whatever"));
            Assert.AreEqual("PI", SlotTag.For("Pinball", "Whatever"));
        }

        [Test]
        public void SlotTag_FromTheName()
        {
            Assert.AreEqual("SH", SlotTag.For("", "Small Heal"));
            Assert.AreEqual("GA", SlotTag.For(null, "Gather"));
            Assert.AreEqual("IA", SlotTag.For(" ", "Ingredient A"));
            Assert.AreEqual("?", SlotTag.For(null, ""));
        }
    }
}
