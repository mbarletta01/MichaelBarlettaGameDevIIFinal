using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Systems;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GarlicGame.Player
{
    /// <summary>
    /// Player side of interacting: nearest usable IInteractable, prompt, Interact button.
    /// Busy interactable = Interacting state (no move / combat); presses go to it until done.
    /// </summary>
    [RequireComponent(typeof(PlayerStateController))]
    public class PlayerInteractor : MonoBehaviour, IInteractor
    {
        [Tooltip("Button action. Empty = Player/Interact.")]
        [SerializeField] private InputActionReference interactAction;

        [Tooltip("Reach from body center (tiles).")]
        [SerializeField, Min(0.1f)] private float reach = 1.8f;

        [Tooltip("Body center height for a 1-tile body.")]
        [SerializeField] private float bodyCenterHeight = 0.5f;

        [Header("Debug")]
        [SerializeField] private bool showPrompt = true;

        private PlayerStateController state;
        private Rigidbody2D body;
        private InputAction interact;
        private IInteractable busyWith;   // the one currently holding a window open
        private IInteractable nearest;    // the one the prompt is offering
        private Vector2 nearestTop;       // world point just above it, for the prompt
        private int interactedFrame = -1;

        private readonly List<Collider2D> overlaps = new List<Collider2D>();
        private ContactFilter2D filter;

        // --- IInteractor: what interactables are allowed to see ---
        public GameObject GameObject => gameObject;
        // Fresh from cached components: no wake-order dependency.
        public InventoryModel Inventory => inventory != null ? inventory.Items : null;
        public Wallet Wallet { get; private set; }
        public Health Health { get; private set; }

        /// <summary>Interact button (this player's copy). Shared-button rule and badges read it.</summary>
        public InputAction InteractAction => interact;

        /// <summary>The prompt is up: a press would interact. Wins a button shared with an ability.</summary>
        public bool HasPrompt => busyWith == null && nearest != null && nearest.CanInteract;

        /// <summary>Interact fired this frame (the prompt may already be gone).</summary>
        public bool InteractedThisFrame => interactedFrame == Time.frameCount;

        /// <summary>Prompt verb ("Talk"), or null with no prompt.</summary>
        public string PromptVerb => showPrompt && HasPrompt ? nearest.Prompt : null;

        /// <summary>World point just above the thing on offer (top of its collider).</summary>
        public Vector2 PromptAnchor => nearestTop;

        private PlayerInventory inventory;

        private Vector2 BodyCenter => BodyScale.PointAboveFeet(transform, bodyCenterHeight);

        private void Awake()
        {
            state = GetComponent<PlayerStateController>();
            body = GetComponent<Rigidbody2D>();
            inventory = GetComponent<PlayerInventory>();
            Wallet = GetComponent<Wallet>();
            Health = GetComponent<Health>();

            // Interactables are triggers: include them.
            filter = new ContactFilter2D { useTriggers = true };

            interact = PlayerControls.Find(this, interactAction, "Player/Interact");
            if (interact == null)
                Debug.LogError($"{nameof(PlayerInteractor)}: no Interact action found. Assign one in the Inspector.", this);
        }

        private void OnEnable()
        {
            interact?.Enable();
            state.StateChanged += OnStateChanged;
        }

        private void OnDisable()
        {
            state.StateChanged -= OnStateChanged;
            if (busyWith != null) EndBusy();
        }

        /// <summary>Taken over (hit): close any window.</summary>
        private void OnStateChanged(PlayerState previous, PlayerState next)
        {
            if (previous == PlayerState.Interacting && next != PlayerState.Interacting && busyWith != null)
            {
                busyWith.CancelInteraction();
                busyWith = null;
            }
        }

        private void Update()
        {
            if (interact == null) return;

            // Whoever is busy keeps the focus until it says it is done.
            if (busyWith != null && !busyWith.IsBusy) EndBusy();

            nearest = busyWith ?? FindNearest();

            if (interact.WasPressedThisFrame() && nearest != null && (nearest.IsBusy || nearest.CanInteract))
            {
                interactedFrame = Time.frameCount;
                nearest.Interact(this);
                if (nearest.IsBusy) BeginBusy(nearest);
                else if (busyWith == nearest) EndBusy();
            }
        }

        private void FixedUpdate()
        {
            // Stand still in windows: frictionless physics would keep sliding.
            if (busyWith != null && body != null) body.linearVelocity = Vector2.zero;
        }

        private void BeginBusy(IInteractable interactable)
        {
            busyWith = interactable;
            state.Enter(PlayerState.Interacting); // locks movement and combat while the window is open
        }

        private void EndBusy()
        {
            IInteractable finished = busyWith;
            busyWith = null;
            finished?.CancelInteraction();
            state.Exit(PlayerState.Interacting);
        }

        /// <summary>Closest usable interactable in reach.</summary>
        private IInteractable FindNearest()
        {
            // Calm moments only (not dodging, swinging...).
            if (state.Current != PlayerState.Normal) return null;

            overlaps.Clear();
            Physics2D.OverlapCircle(BodyCenter, reach, filter, overlaps);

            IInteractable best = null;
            float bestDistance = float.MaxValue;
            foreach (Collider2D col in overlaps)
            {
                var candidate = col.GetComponentInParent<IInteractable>();
                if (candidate == null || !candidate.CanInteract) continue;

                float distance = Vector2.Distance(BodyCenter, col.transform.position);
                if (distance >= bestDistance) continue;
                best = candidate;
                bestDistance = distance;
                nearestTop = TopOf(candidate, col);
            }
            return best;
        }

        /// <summary>Top of what it looks like (its sprite), else of its collider. Talk triggers can be wide.</summary>
        private static Vector2 TopOf(IInteractable candidate, Collider2D col)
        {
            Bounds bounds = col.bounds;
            if (candidate is Component owner)
            {
                var sprite = owner.GetComponentInChildren<SpriteRenderer>();
                if (sprite != null && sprite.sprite != null) bounds = sprite.bounds;
            }
            return new Vector2(bounds.center.x, bounds.max.y);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.4f, 0.9f, 1f, 0.7f);
            Gizmos.DrawWireSphere(BodyScale.PointAboveFeet(transform, bodyCenterHeight), reach);
        }
    }
}
