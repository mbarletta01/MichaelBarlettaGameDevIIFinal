using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Systems
{
    /// <summary>
    /// Talkable character: each Interact shows the next box; the last ends it.
    ///   - Dialogue asset (recommended): conditional conversations with effects. See DialogueDefinition.
    ///   - Quick lines: a plain fixed list.
    /// Lines appear letter by letter (TextReveal, DialogueConfig): a press while typing shows the rest, the next goes on.
    /// Finishing counts for Talk To objectives. Draws nothing: the UI's DialogueBox shows Speaking.
    /// </summary>
    public class NpcDialogue : NpcBase
    {
        /// <summary>The conversation on screen, or null.</summary>
        public static NpcDialogue Speaking { get; private set; }

        /// <summary>A new line started (or a conversation ended: Speaking is null).</summary>
        public static event System.Action LineChanged;

        [Tooltip("How text appears. Empty = the shared DialogueConfig.")]
        [SerializeField] private DialogueConfig config;

        [Tooltip("Everything this character can say.")]
        [SerializeField] private DialogueDefinition dialogue;

        [Tooltip("Restart from the top each time. Off: interrupted conversations resume.")]
        [SerializeField] private bool restartEachTime = true;

        [Header("Quick lines (only used when Dialogue is empty)")]
        [Tooltip("One text box per entry, always the same.")]
        [TextArea, SerializeField] private string[] lines = { "Hello there." };
        [Tooltip("Optional: started when the quick lines finish.")]
        [SerializeField] private QuestDefinition questToGive;

        private readonly List<DialogueLine> playing = new List<DialogueLine>();
        private DialogueDefinition.Conversation playingConversation; // null while quick lines play
        private int lineIndex = -1;                                  // -1 = not talking

        // Resume point (Restart Each Time off).
        private object resumeKey;
        private int resumeIndex;

        private readonly TextReveal reveal = new TextReveal();

        public DialogueDefinition Dialogue => dialogue;

        public override bool CanInteract =>
            dialogue != null ? dialogue.Pick(GameSession.Instance) != null : lines != null && lines.Length > 0;

        public override bool IsBusy => lineIndex >= 0;

        // ---------- What the dialogue box shows ----------
        public string LineSpeakerName { get; private set; } = "";
        public Sprite LinePortrait { get; private set; }
        public string LineText => reveal.Text;
        public int VisibleLetters => reveal.Visible;
        public bool IsTyping => !reveal.IsDone;
        public bool IsLastLine => lineIndex >= playing.Count - 1;

        private void Reset() => SetDefaults("Villager", "Talk");

        private void OnValidate() => ConfigAutoAssign.Fill(ref config, this);

        private void Awake() => ConfigAutoAssign.Fill(ref config, this);

        private void Update()
        {
            if (IsBusy && config != null)
                reveal.Tick(Time.unscaledDeltaTime, config.LettersPerSecond, config.SentencePause, config.CommaPause);
        }

        public override void Interact(IInteractor interactor)
        {
            // Still typing: show the whole line first.
            if (IsBusy && IsTyping)
            {
                reveal.Finish();
                return;
            }

            if (lineIndex < 0)
            {
                if (!Begin()) return;
            }
            else
            {
                lineIndex++;
            }

            if (lineIndex >= playing.Count) Finish();
            else ShowLine();
        }

        /// <summary>Start typing the current line; tell the dialogue box.</summary>
        private void ShowLine()
        {
            DialogueLine line = playing[lineIndex];
            SpeakerDefinition who = SpeakerFor(line);
            LineSpeakerName = !string.IsNullOrEmpty(line.Speaker) ? (who != null ? who.DisplayName : line.Speaker)
                : dialogue != null && !string.IsNullOrEmpty(dialogue.SpeakerName) ? dialogue.SpeakerName
                : DisplayName;
            LinePortrait = who != null ? who.PortraitFor(line.Expression) : null;
            reveal.Start(line.Text, instant: config == null);
            Speaking = this;
            SafeEvent.Raise(LineChanged, this);
        }

        private void StopShowing()
        {
            if (Speaking != this) return;
            Speaking = null;
            SafeEvent.Raise(LineChanged, this);
        }

        private void OnDisable() => StopShowing();

        /// <summary>Pick a conversation and load its lines. False if nothing to say.</summary>
        private bool Begin()
        {
            playing.Clear();
            object key;

            if (dialogue != null)
            {
                playingConversation = dialogue.Pick(GameSession.Instance);
                if (playingConversation == null) return false;
                DialogueDefinition.ParseScript(playingConversation.Script, playing);
                key = playingConversation;
            }
            else
            {
                if (lines == null || lines.Length == 0) return false;
                playingConversation = null;
                foreach (string line in lines)
                    if (!string.IsNullOrWhiteSpace(line)) playing.Add(new DialogueLine("", line));
                key = this;
            }

            bool resume = !restartEachTime && ReferenceEquals(resumeKey, key);
            lineIndex = resume ? Mathf.Clamp(resumeIndex, 0, Mathf.Max(0, playing.Count - 1)) : 0;
            resumeKey = null;
            return true; // no lines = finish at once (effects only)
        }

        private void Finish()
        {
            DialogueDefinition.Conversation finished = playingConversation;
            StopShowing();
            lineIndex = -1;
            playing.Clear();
            playingConversation = null;

            GameSession session = GameSession.Instance;
            // Report first, then effects: starting a quest mustn't count as its talk.
            session.Quests.ReportTalk(dialogue, DisplayName);
            if (finished != null) DialogueDefinition.RunEndActions(finished, session);
            else if (questToGive != null) session.Quests.Start(questToGive);
        }

        public override void CancelInteraction()
        {
            if (lineIndex >= 0)
            {
                resumeKey = (object)playingConversation ?? this; // interrupted mid-sentence: pick this line up next time
                resumeIndex = lineIndex;
            }
            StopShowing();
            lineIndex = -1;
            playing.Clear();
            playingConversation = null;
        }

        /// <summary>Line speaker: [Name] tag via ContentCatalog, else this NPC's. Null = name only, no portrait.</summary>
        private SpeakerDefinition SpeakerFor(DialogueLine line)
        {
            if (string.IsNullOrEmpty(line.Speaker)) return Speaker;
            if (Speaker != null && Speaker.Matches(line.Speaker)) return Speaker;
            ContentCatalog catalog = ContentCatalog.Load();
            return catalog != null ? catalog.FindSpeaker(line.Speaker) : null;
        }
    }
}
