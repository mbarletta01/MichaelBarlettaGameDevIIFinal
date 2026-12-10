using System.Collections.Generic;
using System.Text;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>
    /// Floor plate: ON while something heavy is on it. Push blocks always count; characters if Characters Count.
    /// Gates and lights listen. Not remembered: blocks go back with the room, so plates do too
    /// (a Stays Open gate keeps the result). Area = its trigger BoxCollider2D.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class PressurePlate : WorldSignal
    {
        private static readonly ContactFilter2D SolidOnly = new ContactFilter2D { useTriggers = false };

        [SerializeField] private PressurePlateConfig config;

        [Tooltip("Players and enemies press it too. Off = blocks only (block puzzles).")]
        [SerializeField] private bool charactersCount = true;

        private BoxCollider2D area;
        private readonly PlateTimer timer = new PlateTimer();
        private readonly List<Collider2D> overlaps = new List<Collider2D>();
        private string pressedBy = "nothing";

        public PressurePlateConfig Config => config;

        protected override bool CanBeRemembered => false;
        protected override string OnWord => "pressed";
        protected override string OffWord => "released";

        protected override void Awake()
        {
            ConfigAutoAssign.Fill(ref config, this);
            area = GetComponent<BoxCollider2D>();
            area.isTrigger = true; // never in the way
            base.Awake();
        }

        private void OnValidate() => ConfigAutoAssign.Fill(ref config, this);

        private void FixedUpdate()
        {
            if (config == null) return;
            bool pressed = FindWeight(out string what);
            if (pressed) pressedBy = what;
            if (timer.Update(pressed, Time.time, config.ReleaseDelay))
                SetOn(timer.IsOn, timer.IsOn ? $"by {pressedBy}" : "nothing on it");
        }

        /// <summary>A block (or character, if allowed) inside the press area.</summary>
        private bool FindWeight(out string what)
        {
            what = "nothing";
            Bounds b = area.bounds;
            overlaps.Clear();
            Physics2D.OverlapBox(b.center, (Vector2)b.size * config.PressArea, 0f, SolidOnly, overlaps);
            foreach (Collider2D c in overlaps)
            {
                Rigidbody2D rb = c.attachedRigidbody;
                if (rb == null || rb.bodyType == RigidbodyType2D.Static) continue; // walls, tiles
                bool block = rb.GetComponent<PushBlock>() != null;
                bool character = rb.TryGetComponent(out Hurtbox hurtbox) && hurtbox.Team != Team.World;
                if (block || (charactersCount && character))
                {
                    what = rb.name;
                    return true;
                }
            }
            return false;
        }

        public override void AppendDebugInfo(StringBuilder into)
        {
            base.AppendDebugInfo(into);
            into.Append("pressed by: ").AppendLine(charactersCount ? "blocks and characters" : "blocks only");
            if (IsOn) into.Append("weight on it: ").AppendLine(pressedBy);
        }
    }
}
