namespace GarlicGame.Systems
{
    /// <summary>
    /// Letter-by-letter dialogue: how many characters show. Steady speed, a short wait after punctuation.
    /// Plain class, real seconds; NpcDialogue owns it, the dialogue box reads Visible.
    /// </summary>
    public class TextReveal
    {
        public string Text { get; private set; } = "";
        public int Visible { get; private set; }
        public bool IsDone => Visible >= Text.Length;

        private float waitLeft; // seconds until the next letter

        /// <summary>Start a new line from nothing (or all at once if `instant`).</summary>
        public void Start(string text, bool instant = false)
        {
            Text = text ?? "";
            Visible = instant ? Text.Length : 0;
            waitLeft = 0f;
        }

        /// <summary>Show the rest now (a press while typing).</summary>
        public void Finish() => Visible = Text.Length;

        /// <summary>Advance by `dt` real seconds. Returns letters added this tick.</summary>
        public int Tick(float dt, float lettersPerSecond, float sentencePause, float commaPause)
        {
            if (IsDone) return 0;
            if (lettersPerSecond <= 0f) { int all = Text.Length - Visible; Finish(); return all; }

            int added = 0;
            waitLeft -= dt;
            while (waitLeft <= 0f && !IsDone)
            {
                char shown = Text[Visible];
                Visible++;
                added++;
                waitLeft += 1f / lettersPerSecond + PauseAfter(shown, sentencePause, commaPause);
            }
            return added;
        }

        /// <summary>Extra wait after a letter: sentence ends and commas breathe. Spaces never wait.</summary>
        public static float PauseAfter(char c, float sentencePause, float commaPause)
        {
            switch (c)
            {
                case '.': case '!': case '?': return sentencePause;
                case ',': case ';': case ':': return commaPause;
                default: return 0f;
            }
        }
    }
}
