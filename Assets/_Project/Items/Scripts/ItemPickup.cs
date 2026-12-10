using System;
using System.Text;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Enemies;
using GarlicGame.World;
using UnityEngine;

namespace GarlicGame.Systems
{
    /// <summary>
    /// Item in the world. Interact to take (or Auto Pickup On Touch). Full bag = stays; partial stacks keep the rest.
    /// Placed pickups are remembered once taken (auto id); runtime drops aren't.
    /// Solid (non-trigger) collider works too: the player's reach finds both.
    /// </summary>
    public class ItemPickup : MonoBehaviour, IInteractable, IDebugInfo
    {
        [SerializeField] private ItemDefinition item;
        [SerializeField, Min(1)] private int count = 1;

        [Tooltip("Pick up just by walking into it, no button press. Off = press Interact.")]
        [SerializeField] private bool autoPickupOnTouch;

        [Tooltip("Not offered while any enemy has noticed a player. World-object rule.")]
        [SerializeField] private bool waitForCalm;

        [Tooltip("Story flag set when taken. Empty = none.")]
        [SerializeField] private string flagOnTake = "";

        [Tooltip("Automatic, never edit. Remembers this pickup was taken. Empty = not remembered.")]
        [SerializeField, ReadOnly] private string persistentId = "";

        private string SaveKey => $"{gameObject.scene.name}/{persistentId}";

        private void Awake()
        {
            // Already taken: hide.
            if (!string.IsNullOrEmpty(persistentId) && GameSession.Instance.IsPickupCollected(SaveKey)) Destroy(gameObject);
        }

        /// <summary>Fully taken by someone. Static: any listener (weapons, notices) filters by taker.</summary>
        public static event Action<ItemDefinition, IInteractor> AnyTaken;

        public ItemDefinition Item => item;

        public string Prompt => item == null ? "Pick up" : count > 1 ? $"Pick up {item.DisplayName} x{count}" : $"Pick up {item.DisplayName}";
        public bool CanInteract => item != null && count > 0 && !HeldBackByFight;
        public bool IsBusy => false; // instant: never holds the player

        private bool HeldBackByFight => waitForCalm && EnemyBase.AnyHasNoticedTarget;

        // F1 only for calm-only pickups: the ones where "why can't I take it" comes up.
        private void OnEnable() { if (waitForCalm) WorldDebugList.Join(this); }
        private void OnDisable() => WorldDebugList.Leave(this);

        public string DebugTitle => name;

        public void AppendDebugInfo(StringBuilder into)
        {
            into.Append("item: ").AppendLine(item != null ? $"{item.DisplayName} x{count}" : "none");
            into.Append("take: ").AppendLine(autoPickupOnTouch ? "walk over" : "press Interact");
            into.Append("in a fight now: ").AppendLine(HeldBackByFight ? "yes, waiting" : "no");
        }

        /// <summary>Set up a pickup created at runtime.</summary>
        public void Setup(ItemDefinition newItem, int newCount)
        {
            item = newItem;
            count = Mathf.Max(1, newCount);
        }

        /// <summary>Create a pickup. One builder for drops, loot, etc.</summary>
        public static ItemPickup Spawn(ItemDefinition item, int count, Vector2 position,
            Sprite sprite = null, Material material = null, float size = 0.4f, Color? color = null, bool autoPickup = false)
        {
            if (item == null || count <= 0) return null;

            var go = new GameObject("Pickup_" + item.DisplayName) { layer = PhysicsLayers.Pickup };
            go.transform.position = position;
            go.transform.localScale = new Vector3(size, size, 1f);

            if (sprite != null)
            {
                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sortingLayerID = SortingLayers.World;
                renderer.sprite = sprite;
                renderer.color = color ?? new Color(1f, 0.85f, 0.3f);
                if (material != null) renderer.sharedMaterial = material;
            }

            var trigger = go.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 1f; // scaled by size above: about half a tile across

            ItemPickup pickup = go.AddComponent<ItemPickup>();
            pickup.Setup(item, count);
            pickup.autoPickupOnTouch = autoPickup;
            return pickup;
        }

        public void Interact(IInteractor interactor) => GiveTo(interactor);

        public void CancelInteraction() { } // instant: nothing to stop

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!autoPickupOnTouch) return;
            var interactor = other.GetComponentInParent<IInteractor>();
            if (interactor != null) GiveTo(interactor);
        }

        private void GiveTo(IInteractor interactor)
        {
            if (HeldBackByFight)
            {
                GameLog.Write(LogCategory.State, $"Pickup: {name} not taken, enemies are fighting", this);
                return;
            }
            if (!CanInteract || interactor?.Inventory == null) return;

            int leftOver = interactor.Inventory.Add(item, count);
            if (leftOver == count) return; // nothing fit: leave it where it is

            count = leftOver;
            if (count > 0) return;
            if (!string.IsNullOrEmpty(persistentId)) GameSession.Instance.MarkPickupCollected(SaveKey);
            if (!string.IsNullOrEmpty(flagOnTake)) GameSession.Instance.SetFlag(flagOnTake);
            GameLog.Write(LogCategory.State, $"Pickup: {item.DisplayName} taken by {interactor.GameObject.name}" +
                (string.IsNullOrEmpty(flagOnTake) ? "" : $", flag {flagOnTake} set"), this);
            SafeEvent.Raise(AnyTaken, item, interactor, this);
            Destroy(gameObject);
        }

#if UNITY_EDITOR
        // Unique id per placed pickup (fresh after Ctrl+D). Not for prefabs, Play mode or runtime drops.
        private void OnValidate()
        {
            if (Application.isPlaying || UnityEditor.EditorUtility.IsPersistent(this) || !gameObject.scene.IsValid()) return;
            if (UnityEditor.SceneManagement.PrefabStageUtility.GetPrefabStage(gameObject) != null) return;
            if (!string.IsNullOrEmpty(persistentId) && !HasDuplicateId()) return;

            persistentId = System.Guid.NewGuid().ToString("N");
            // Deferred: dirtying inside OnValidate is unreliable.
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (this == null) return;
                UnityEditor.EditorUtility.SetDirty(this);
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
            };
        }

        private bool HasDuplicateId()
        {
            foreach (ItemPickup other in FindObjectsByType<ItemPickup>(FindObjectsInactive.Include))
                if (other != this && other.gameObject.scene == gameObject.scene && other.persistentId == persistentId)
                    return true;
            return false;
        }
#endif
    }
}
