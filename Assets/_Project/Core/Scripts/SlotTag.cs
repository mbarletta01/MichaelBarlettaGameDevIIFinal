namespace GarlicGame.Data
{
    /// <summary>The 2-letter placeholder on a square with no icon. No scene. Tested in SlotTagTests.</summary>
    public static class SlotTag
    {
        public const int Length = 2;

        /// <summary>The set tag (cut to 2), else the name's first letters: "Small Heal" -> "SH", "Gather" -> "GA".</summary>
        public static string For(string tag, string name)
        {
            if (!string.IsNullOrWhiteSpace(tag)) return Cut(tag.Trim()).ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(name)) return "?";

            string[] words = name.Trim().Split(new[] { ' ', '_', '-' }, System.StringSplitOptions.RemoveEmptyEntries);
            if (words.Length >= 2) return (words[0].Substring(0, 1) + words[1].Substring(0, 1)).ToUpperInvariant();
            return Cut(words[0]).ToUpperInvariant();
        }

        private static string Cut(string text) => text.Length <= Length ? text : text.Substring(0, Length);
    }
}
