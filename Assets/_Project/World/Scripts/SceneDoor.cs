using UnityEngine;

namespace GarlicGame.Systems
{
    /// <summary>Interact to travel to a scene's named SceneEntry. Keeps the session. Needs a trigger collider.</summary>
    public class SceneDoor : MonoBehaviour, IInteractable
    {
        [Tooltip("Scene name. Must be in the build list.")]
        [SerializeField] private string targetScene = "";

        [Tooltip("SceneEntry to arrive at. Empty = default spot.")]
        [SerializeField] private string targetEntry = "";

        [Tooltip("Shown when the player is close enough.")]
        [SerializeField] private string prompt = "Go";

        [Tooltip("Locked until these signals are on (e.g. RoomEncounter). None = never locked. Add a Gate so it reads.")]
        [SerializeField] private World.SignalInput unlockedWhen = new World.SignalInput();

        public string Prompt => prompt;
        public bool IsLocked => unlockedWhen.Total > 0 && !unlockedWhen.IsSatisfied;
        public bool CanInteract => !string.IsNullOrEmpty(targetScene) && !IsLocked;
        public bool IsBusy => false;

        public void Interact(IInteractor interactor) => GameSession.Instance.TravelTo(targetScene, targetEntry);

        public void CancelInteraction() { }
    }
}
