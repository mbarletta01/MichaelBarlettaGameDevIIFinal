using GarlicGame.Systems;
using UnityEngine;
using UnityEngine.UI;

namespace GarlicGame.UI
{
    /// <summary>Draws GameOverScreen: the darkening as you die, and opens / closes the EndScreen prompt. Watches only.</summary>
    public class GameOverView : MonoBehaviour
    {
        [Tooltip("Full-screen image tinted by the defeat fade.")]
        [SerializeField] private Image fade;
        [SerializeField] private EndScreen endScreen;

        private void OnEnable() => GameOverScreen.Changed += OnChanged;
        private void OnDisable() => GameOverScreen.Changed -= OnChanged;

        private void OnChanged()
        {
            GameOverScreen flow = GameOverScreen.Current;
            if (flow != null && flow.ShowsPrompt) endScreen.Show(flow.PromptTitle, flow.IsVictory);
            else if (endScreen.IsOpen) endScreen.Close();
        }

        private void LateUpdate()
        {
            Color tint = GameOverScreen.Current != null ? GameOverScreen.Current.Fade : Color.clear;
            fade.color = tint;
            fade.enabled = tint.a > 0f;
        }
    }
}
