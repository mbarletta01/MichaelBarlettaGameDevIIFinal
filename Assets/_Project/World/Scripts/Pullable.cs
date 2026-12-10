using System;
using System.Text;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Systems;
using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>
    /// A light thing the whip yanks to you (Pull Filter = Lash): flies straight to the puller, over gaps and ledges.
    /// On an ItemPickup it's then picked up (bag full = it lands at your feet). Hit via a Hurtbox (team World)
    /// on the same object; its trigger collider is enough.
    /// </summary>
    [RequireComponent(typeof(Hurtbox))]
    public class Pullable : MonoBehaviour, IAutoTargetRules, IDebugInfo
    {
        [Tooltip("Flight speed toward the puller (tiles/s).")]
        [SerializeField, Min(0.1f)] private float pullSpeed = 14f;
        [Tooltip("Stops this close to the puller's feet (tiles).")]
        [SerializeField, Min(0f)] private float stopDistance = 0.3f;
        [Tooltip("Which hits pull it. Usually Only Attacks = Lash.")]
        [SerializeField] private HitFilter pullFilter = new HitFilter();

        private Hurtbox hurtbox;
        private Transform puller;
        private string lastResult = "not pulled yet";

        public bool IsFlying => puller != null;

        /// <summary>Started flying toward a puller (views, sounds).</summary>
        public event Action<Pullable> Pulled;

        public bool CanBeAutoTargeted => false;
        public bool OncePerChain => true;
        public string DebugTitle => name;

        private void Awake()
        {
            hurtbox = GetComponent<Hurtbox>();
            if (hurtbox.Team != Team.World)
                Debug.LogWarning($"{name}: its Hurtbox team is {hurtbox.Team}; set it to World so the whip can reach it.", this);
        }

        private void OnEnable()
        {
            hurtbox.Hit += OnHit;
            WorldDebugList.Join(this);
        }

        private void OnDisable()
        {
            hurtbox.Hit -= OnHit;
            WorldDebugList.Leave(this);
        }

        private void OnHit(HitInfo hit)
        {
            if (IsFlying || hit.Source == null) return;
            string attacker = hit.Tag != null ? hit.Tag.name : hit.Source.name;
            if (!pullFilter.Accepts(hit, out string why))
            {
                GameLog.Write(LogCategory.World, $"{name} ignored a hit from {attacker}: {why}", this);
                return;
            }
            puller = hit.Source.transform;
            float distance = Vector2.Distance(transform.position, puller.position);
            lastResult = $"pulled by {attacker} from {distance:0.0} tiles";
            GameLog.Write(LogCategory.World, $"{name} {lastResult}", this);
            SafeEvent.Raise(Pulled, this, this);
        }

        private void Update()
        {
            if (!IsFlying) return;
            Vector2 to = puller.position;
            transform.position = Vector2.MoveTowards(transform.position, to, pullSpeed * Time.deltaTime);
            if (Vector2.Distance(transform.position, to) > stopDistance) return;
            Arrive();
        }

        // At the puller's feet: a pickup goes in their bag.
        private void Arrive()
        {
            Transform arrivedAt = puller;
            puller = null;
            var pickup = GetComponent<ItemPickup>();
            var interactor = arrivedAt.GetComponentInParent<IInteractor>();
            if (pickup != null && interactor != null) pickup.Interact(interactor); // destroys it if it fit
            lastResult = "arrived";
        }

        public void AppendDebugInfo(StringBuilder into)
        {
            into.Append("last: ").AppendLine(lastResult);
            into.Append("pulled by: ").AppendLine(pullFilter.Describe());
        }
    }
}
