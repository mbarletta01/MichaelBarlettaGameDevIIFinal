using System.Collections.Generic;

namespace GarlicGame.Player
{
    /// <summary>
    /// Who gets a press when two actions share a control (Interact + ability slot 2 on Y). By control, never by
    /// button name: remaps keep working. No scene. Tested in SharedButtonRulesTests.
    /// </summary>
    public static class SharedButtonRules
    {
        /// <summary>
        /// Prompt showing and the ability's press came through a control Interact also uses: interact wins,
        /// the ability doesn't start. No prompt = the ability.
        /// </summary>
        public static bool InteractTakesPress<T>(bool promptShowing, IReadOnlyList<T> pressedAbilityControls,
            IReadOnlyList<T> interactControls) where T : class
        {
            if (!promptShowing) return false;
            return SharesAny(pressedAbilityControls, interactControls);
        }

        /// <summary>Any control in both lists.</summary>
        public static bool SharesAny<T>(IReadOnlyList<T> a, IReadOnlyList<T> b) where T : class
        {
            if (a == null || b == null) return false;
            for (int i = 0; i < a.Count; i++)
                for (int j = 0; j < b.Count; j++)
                    if (a[i] != null && Same(a[i], b[j])) return true;
            return false;
        }

        /// <summary>
        /// Bag shortcut: a slot button may bind directly only when no menu action (Submit, Back, navigation...)
        /// uses that control.
        /// </summary>
        public static bool IsFreeOfMenus<T>(T control, IReadOnlyList<IReadOnlyList<T>> menuControls) where T : class
        {
            if (control == null) return false;
            if (menuControls == null) return true;
            foreach (IReadOnlyList<T> controls in menuControls)
                if (controls != null)
                    for (int i = 0; i < controls.Count; i++)
                        if (Same(controls[i], control)) return false;
            return true;
        }

        private static bool Same<T>(T a, T b) => EqualityComparer<T>.Default.Equals(a, b);
    }
}
