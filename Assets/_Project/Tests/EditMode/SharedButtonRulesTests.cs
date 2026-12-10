using System.Collections.Generic;
using GarlicGame.Player;
using GarlicGame.Systems;
using NUnit.Framework;

namespace GarlicGame.Tests
{
    /// <summary>SharedButtonRules (Interact vs slot 2, bag shortcut) and BindingsVersionRules.</summary>
    public class SharedButtonRulesTests
    {
        // Stand-ins for real controls: compared by identity.
        private class Control
        {
            public readonly string Name;
            public Control(string name) => Name = name;
        }

        private readonly Control y = new Control("Y"), b = new Control("B"), a = new Control("A"), e = new Control("E"),
            v = new Control("V"), up = new Control("dpad up");

        [Test]
        public void PromptShowing_PressOnSharedControl_InteractWins()
        {
            Assert.IsTrue(SharedButtonRules.InteractTakesPress(true, new[] { y }, new[] { e, y }));
        }

        [Test]
        public void NoPrompt_TheAbility()
        {
            Assert.IsFalse(SharedButtonRules.InteractTakesPress(false, new[] { y }, new[] { e, y }));
        }

        [Test]
        public void PromptShowing_PressOnOwnControl_TheAbility()
        {
            // Keyboard: V is the slot, E interacts. Nothing shared.
            Assert.IsFalse(SharedButtonRules.InteractTakesPress(true, new[] { v }, new[] { e, y }));
        }

        [Test]
        public void Remapped_SlotOntoInteractKey_RuleFollowsTheControl()
        {
            // Slot moved to E by a remap: E is now the shared one, Y no longer.
            Assert.IsTrue(SharedButtonRules.InteractTakesPress(true, new[] { e }, new[] { e }));
            Assert.IsFalse(SharedButtonRules.InteractTakesPress(true, new[] { y }, new[] { e }));
        }

        [Test]
        public void NothingPressed_TheAbilityIsNotStolen()
        {
            Assert.IsFalse(SharedButtonRules.InteractTakesPress(true, new Control[0], new[] { y }));
            Assert.IsFalse(SharedButtonRules.InteractTakesPress<Control>(true, null, new[] { y }));
        }

        [Test]
        public void Shortcut_OnlyForControlsNoMenuUses()
        {
            var menus = new List<IReadOnlyList<Control>> { new[] { a }, new[] { b }, new[] { up } }; // Submit, Back, Navigate
            Assert.IsTrue(SharedButtonRules.IsFreeOfMenus(y, menus));
            Assert.IsFalse(SharedButtonRules.IsFreeOfMenus(b, menus));
            Assert.IsFalse(SharedButtonRules.IsFreeOfMenus(a, menus));
            Assert.IsFalse(SharedButtonRules.IsFreeOfMenus<Control>(null, menus));
        }

        [Test]
        public void BindingsVersion_OlderSave_ResetsGamepadOnce()
        {
            Assert.IsTrue(BindingsVersionRules.NeedsGamepadReset(0, 2));
            Assert.IsTrue(BindingsVersionRules.NeedsGamepadReset(1, 2));
            Assert.IsFalse(BindingsVersionRules.NeedsGamepadReset(2, 2));
            Assert.IsFalse(BindingsVersionRules.NeedsGamepadReset(3, 2));
        }

        [Test]
        public void BindingsVersion_OnlyGamepadBindingsCleared()
        {
            Assert.IsTrue(BindingsVersionRules.IsGamepadPath("<Gamepad>/buttonEast"));
            Assert.IsFalse(BindingsVersionRules.IsGamepadPath("<Keyboard>/g"));
            Assert.IsFalse(BindingsVersionRules.IsGamepadPath("<Mouse>/rightButton"));
            Assert.IsFalse(BindingsVersionRules.IsGamepadPath(null));
        }
    }
}
