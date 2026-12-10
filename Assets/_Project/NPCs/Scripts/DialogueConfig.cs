using UnityEngine;

namespace GarlicGame.Systems
{
    /// <summary>How dialogue text appears (letter by letter). One shared asset: NPCs/Data/DialogueConfig.</summary>
    [CreateAssetMenu(fileName = "DialogueConfig", menuName = "GarlicGame/Story/Dialogue Config")]
    public class DialogueConfig : ScriptableObject
    {
        [Tooltip("Letters per real second. 0 = whole line at once.")]
        [SerializeField, Min(0f)] private float lettersPerSecond = 40f;
        [Tooltip("Extra wait after . ! ? (real s).")]
        [SerializeField, Min(0f)] private float sentencePause = 0.25f;
        [Tooltip("Extra wait after , ; : (real s).")]
        [SerializeField, Min(0f)] private float commaPause = 0.08f;

        public float LettersPerSecond => lettersPerSecond;
        public float SentencePause => sentencePause;
        public float CommaPause => commaPause;
    }
}
