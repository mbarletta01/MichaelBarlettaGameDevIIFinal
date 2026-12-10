using UnityEngine;
using UnityEngine.Serialization;

namespace GarlicGame.Systems
{
    /// <summary>
    /// Base for NPCs (non-combatants). Subclasses implement:
    ///   IsBusy               window holding the player
    ///   Interact()           what Interact does
    ///   CancelInteraction()  close and release the player
    /// Found through IInteractable.
    /// </summary>
    public abstract class NpcBase : MonoBehaviour, IInteractable
    {
        [Tooltip("Name shown in this NPC's dialogue box or shop window.")]
        // Keeps values from old field names on NpcDialogue / MerchantShop.
        [FormerlySerializedAs("speakerName"), FormerlySerializedAs("shopName")]
        [SerializeField] private string displayName = "Villager";

        [Tooltip("Prompt verb (Talk, Trade).")]
        [SerializeField] private string prompt = "Talk";

        [Tooltip("Optional Speaker asset; its Display Name wins.")]
        [SerializeField] private Data.SpeakerDefinition speaker;

        public string DisplayName => speaker != null ? speaker.DisplayName : displayName;
        public Data.SpeakerDefinition Speaker => speaker;

        // --- IInteractable ---
        public string Prompt => prompt;
        /// <summary>Virtual: a type may refuse. Default: available.</summary>
        public virtual bool CanInteract => true;
        public abstract bool IsBusy { get; }
        public abstract void Interact(IInteractor interactor);
        public abstract void CancelInteraction();

        /// <summary>Defaults for a subclass's Reset().</summary>
        protected void SetDefaults(string defaultName, string defaultPrompt)
        {
            displayName = defaultName;
            prompt = defaultPrompt;
        }
    }
}
