using GarlicGame.Systems;
using TMPro;
using UnityEngine;

namespace GarlicGame.UI
{
    /// <summary>GameSession notices ("Saved.", "Quest complete: ..."), top right, fading out at the end.</summary>
    public class NoticeView : MonoBehaviour
    {
        [SerializeField] private TMP_Text text;
        [Tooltip("Fade out over the last part of the notice (real s).")]
        [SerializeField, Min(0f)] private float fadeTime = 0.4f;

        private float hideAt = -1f;

        private void OnEnable() => GameSession.NoticeShown += Show;
        private void OnDisable() => GameSession.NoticeShown -= Show;

        private void Show(string notice, float seconds)
        {
            text.text = notice;
            hideAt = Time.unscaledTime + seconds;
        }

        private void LateUpdate()
        {
            float left = hideAt - Time.unscaledTime;
            text.enabled = left > 0f;
            if (left > 0f) text.alpha = fadeTime > 0f ? Mathf.Clamp01(left / fadeTime) : 1f;
        }
    }
}
