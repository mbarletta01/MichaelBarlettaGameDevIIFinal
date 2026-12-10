namespace GarlicGame.Systems
{
    /// <summary>Bindings version rules, no scene. Tested in BindingsVersionTests.</summary>
    public static class BindingsVersionRules
    {
        /// <summary>Saved version older than the shipped one: clear old gamepad remaps.</summary>
        public static bool NeedsGamepadReset(int savedVersion, int currentVersion) => savedVersion < currentVersion;

        /// <summary>A shipped gamepad binding (its original path, not the remap).</summary>
        public static bool IsGamepadPath(string path) => !string.IsNullOrEmpty(path) && path.StartsWith("<Gamepad>");
    }
}
