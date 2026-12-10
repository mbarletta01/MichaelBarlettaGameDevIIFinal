using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>
    /// A wave in a RoomEncounter: put this on a child of the encounter and parent that wave's enemies to it.
    /// Waves go in hierarchy order, after the enemies parented straight to the encounter (the first wave).
    /// Hidden until its turn, then the enemies appear one by one (the encounter's Ambush Stagger).
    /// </summary>
    public class EncounterWave : MonoBehaviour
    {
        [Tooltip("Come in once this many earlier enemies are still up. 0 = all down.")]
        [SerializeField, Min(0)] private int startWhenLeft;
        [Tooltip("Pause before it comes in (s).")]
        [SerializeField, Min(0f)] private float delay = 1f;

        public int StartWhenLeft => startWhenLeft;
        public float Delay => delay;

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.7f, 0.2f, 0.8f);
            foreach (Transform child in transform)
                Gizmos.DrawLine(transform.position, child.position);
            Gizmos.DrawWireSphere(transform.position, 0.3f);
        }
    }
}
