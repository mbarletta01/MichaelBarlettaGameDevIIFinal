using GarlicGame.Combat;
using GarlicGame.Player;
using GarlicGame.Systems;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GarlicGame.UI
{
    /// <summary>
    /// Shows NpcDialogue.Speaking: portrait, name, the line letter by letter, and the "next / end" hint once it's typed.
    /// Not a focus screen: you keep talking with Interact. Watches only; the timing is NpcDialogue's.
    /// </summary>
    public class DialogueBox : MonoBehaviour
    {
        [SerializeField] private GameObject box;
        [SerializeField] private Image portrait;
        [SerializeField] private TMP_Text speakerName;
        [SerializeField] private TMP_Text lineText;
        [SerializeField] private TMP_Text hint;

        private bool hintShown; // hint text built once per line, when typing ends

        private void OnEnable()
        {
            NpcDialogue.LineChanged += Show;
            Show();
        }

        private void OnDisable() => NpcDialogue.LineChanged -= Show;

        private void Show()
        {
            NpcDialogue speaking = NpcDialogue.Speaking;
            box.SetActive(speaking != null);
            if (speaking == null) return;
            speakerName.text = speaking.LineSpeakerName;
            portrait.sprite = speaking.LinePortrait;
            portrait.gameObject.SetActive(speaking.LinePortrait != null);
            lineText.text = speaking.LineText;
            lineText.maxVisibleCharacters = speaking.VisibleLetters;
            hintShown = false; // new line: rebuild the hint when it shows
            hint.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            NpcDialogue speaking = NpcDialogue.Speaking;
            if (speaking == null) return;
            lineText.maxVisibleCharacters = speaking.VisibleLetters;
            bool show = !speaking.IsTyping;
            if (show == hintShown) return; // no new string every frame
            hintShown = show;
            hint.gameObject.SetActive(show);
            if (show) hint.text = $"{InteractButton()}  {(speaking.IsLastLine ? "end" : "next")}";
        }

        /// <summary>The lead player's Interact button(s), as their remaps show it.</summary>
        private static string InteractButton()
        {
            InputAction interact = CombatTarget.Lead != null ? PlayerControls.Find(CombatTarget.Lead, null, "Player/Interact") : null;
            return interact != null ? $"[{interact.GetBindingDisplayString()}]" : "[Interact]";
        }
    }
}
