namespace GarlicGame.UI
{
    /// <summary>Which face-button names a pad shows.</summary>
    public enum PadStyle { Xbox, PlayStation, Nintendo }

    /// <summary>
    /// Badge text for one control: "LB" / "L1" / "F". No scene, no devices. Tested in ButtonBadgeTests.
    /// Pad buttons by position (buttonEast...), so remaps and every pad brand read right.
    /// PlayStation symbols are ones the UI font has (× ○ □ ▲): ✕ and △ are missing from it.
    /// </summary>
    public static class ButtonBadgeRules
    {
        /// <summary>Pad style from a device layout name ("DualSenseGamepadHID" -> PlayStation).</summary>
        public static PadStyle StyleOf(string layout)
        {
            if (string.IsNullOrEmpty(layout)) return PadStyle.Xbox;
            if (layout.Contains("DualShock") || layout.Contains("DualSense")) return PadStyle.PlayStation;
            if (layout.Contains("Switch")) return PadStyle.Nintendo;
            return PadStyle.Xbox; // Xbox, Steam Deck, generic pads
        }

        /// <summary>The control's part of a binding path: "&lt;Gamepad&gt;/buttonEast" -> "buttonEast".</summary>
        public static string ControlName(string path)
        {
            if (string.IsNullOrEmpty(path)) return "";
            int close = path.IndexOf('>');
            string rest = close >= 0 ? path.Substring(close + 1) : path;
            return rest.TrimStart('/');
        }

        /// <summary>Short text for a pad control, e.g. buttonEast -> "B" / "○" / "A".</summary>
        public static string PadText(string control, PadStyle style)
        {
            switch (control)
            {
                case "buttonSouth": return style == PadStyle.PlayStation ? "×" : style == PadStyle.Nintendo ? "B" : "A";
                case "buttonEast": return style == PadStyle.PlayStation ? "○" : style == PadStyle.Nintendo ? "A" : "B";
                case "buttonWest": return style == PadStyle.PlayStation ? "□" : style == PadStyle.Nintendo ? "Y" : "X";
                case "buttonNorth": return style == PadStyle.PlayStation ? "▲" : style == PadStyle.Nintendo ? "X" : "Y";
                case "leftShoulder": return style == PadStyle.PlayStation ? "L1" : style == PadStyle.Nintendo ? "L" : "LB";
                case "rightShoulder": return style == PadStyle.PlayStation ? "R1" : style == PadStyle.Nintendo ? "R" : "RB";
                case "leftTrigger": return style == PadStyle.PlayStation ? "L2" : style == PadStyle.Nintendo ? "ZL" : "LT";
                case "rightTrigger": return style == PadStyle.PlayStation ? "R2" : style == PadStyle.Nintendo ? "ZR" : "RT";
                case "leftStickPress": return style == PadStyle.PlayStation ? "L3" : "LS";
                case "rightStickPress": return style == PadStyle.PlayStation ? "R3" : "RS";
                case "start": return style == PadStyle.PlayStation ? "Opt" : style == PadStyle.Nintendo ? "+" : "Menu";
                case "select": return style == PadStyle.PlayStation ? "Share" : style == PadStyle.Nintendo ? "-" : "View";
                case "dpad/up": return "D↑";
                case "dpad/down": return "D↓";
                case "dpad/left": return "D←";
                case "dpad/right": return "D→";
                default: return control;
            }
        }

        /// <summary>Keyboard / mouse text shortened to fit a badge: "Left Shift" -> "Shift".</summary>
        public static string KeyText(string display)
        {
            switch (display)
            {
                case null: case "": return "";
                case "Left Shift": case "Right Shift": return "Shift";
                case "Left Control": case "Right Control": case "Left Ctrl": case "Right Ctrl": return "Ctrl";
                case "Left Alt": case "Right Alt": return "Alt";
                case "LMB": case "Left Button": case "Left Click": return "LMB";
                case "RMB": case "Right Button": case "Right Click": return "RMB";
                case "MMB": case "Middle Button": case "Middle Click": return "MMB";
                case "Escape": return "Esc";
                case "Space": return "Spc";
                default: return display;
            }
        }
    }
}
