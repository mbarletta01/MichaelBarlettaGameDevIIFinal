using System;
using System.Collections.Generic;
using System.Text;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Systems;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GarlicGame.Player
{
    /// <summary>
    /// Ability slots. Ricochet is fixed on its own button; everything with an AbilityDefinition goes in a slot,
    /// and only listens to that slot's button (PlayerWindUpSkill asks ActionFor). Changed in the bag.
    /// The lead player's slots are saved (GameSession.LoadoutAbilityIds); other players keep theirs per session.
    /// </summary>
    public class PlayerLoadout : MonoBehaviour, IDebugInfo
    {
        [Tooltip("Slot buttons, in slot order. Empty = project actions (Player/Skill3, Player/Skill4).")]
        [SerializeField] private InputActionReference[] slotActions = Array.Empty<InputActionReference>();
        [Tooltip("Slots at the start of a new game. Empty slot = nothing there.")]
        [SerializeField] private AbilityDefinition[] startingSlots = new AbilityDefinition[2];

        private static readonly string[] FallbackSlotActions = { "Player/Skill3", "Player/Skill4" };

        private InputAction[] buttons;
        private AbilityDefinition[] slots;
        private readonly List<PlayerWindUpSkill> slottable = new List<PlayerWindUpSkill>();

        public int SlotCount => FallbackSlotActions.Length;

        /// <summary>Slots changed. For the HUD and the bag.</summary>
        public event Action Changed;

        private bool IsLead => CombatTarget.Lead != null && CombatTarget.Lead.gameObject == gameObject;

        private void Awake()
        {
            buttons = new InputAction[SlotCount];
            for (int i = 0; i < SlotCount; i++)
            {
                InputActionReference reference = i < slotActions.Length ? slotActions[i] : null;
                buttons[i] = PlayerControls.Find(this, reference, FallbackSlotActions[i]);
                if (buttons[i] == null) Debug.LogError($"PlayerLoadout: no {FallbackSlotActions[i]} action for slot {i + 1}.", this);
            }
            foreach (PlayerWindUpSkill skill in GetComponents<PlayerWindUpSkill>())
                if (skill.Ability != null) slottable.Add(skill);
            slots = new AbilityDefinition[SlotCount];
            for (int i = 0; i < SlotCount && i < startingSlots.Length; i++) slots[i] = startingSlots[i]; // until Start
        }

        // Start: CombatTarget.Lead is known by now.
        private void Start()
        {
            var all = new List<AbilityDefinition>();
            foreach (PlayerWindUpSkill skill in slottable) all.Add(skill.Ability);
            IReadOnlyList<string> saved = IsLead ? GameSession.Instance.LoadoutAbilityIds : null;
            slots = LoadoutRules.Restore(saved, all, a => a.Id, startingSlots, SlotCount);
            GameLog.Write(LogCategory.Skills, $"Loadout: {Describe()}" + (saved != null && saved.Count > 0 ? " (saved)" : " (starting)"), this);
            SafeEvent.Raise(Changed, this);
        }

        private void OnEnable()
        {
            if (buttons == null) return;
            foreach (InputAction b in buttons) b?.Enable();
        }

        // ---------- Questions skills and screens ask ----------

        public IReadOnlyList<AbilityDefinition> Slots => slots;

        /// <summary>Slot holding `ability`, or -1.</summary>
        public int SlotOf(AbilityDefinition ability) => ability != null && slots != null ? Array.IndexOf(slots, ability) : -1;

        /// <summary>Button for `ability`: its slot's. Null = not equipped (or asked before our Awake: skills ask again).</summary>
        public InputAction ActionFor(AbilityDefinition ability)
        {
            int slot = SlotOf(ability);
            return slot >= 0 && buttons != null ? buttons[slot] : null;
        }

        /// <summary>Slot's button action (this player's copy), or null.</summary>
        public InputAction SlotAction(int slot) => slot >= 0 && slot < SlotCount && buttons != null ? buttons[slot] : null;

        /// <summary>Skill component behind `ability`, or null.</summary>
        public PlayerWindUpSkill SkillFor(AbilityDefinition ability)
        {
            foreach (PlayerWindUpSkill skill in slottable)
                if (skill != null && skill.Ability == ability) return skill;
            return null;
        }

        /// <summary>Slot button as shown ("G", "RT"…).</summary>
        public string ButtonHint(int slot) =>
            slot >= 0 && slot < SlotCount && buttons[slot] != null ? buttons[slot].GetBindingDisplayString() : "";

        /// <summary>Abilities this player could slot right now: their skill is on and unlocked.</summary>
        public List<AbilityDefinition> Available()
        {
            var list = new List<AbilityDefinition>();
            foreach (PlayerWindUpSkill skill in slottable)
                if (skill != null && skill.isActiveAndEnabled && skill.IsUnlocked) list.Add(skill.Ability);
            return list;
        }

        // ---------- Changing it ----------

        /// <summary>Put `ability` in `slot` (in the other one: they swap). Only while not mid-action.</summary>
        public bool Equip(AbilityDefinition ability, int slot)
        {
            if (!LoadoutRules.Equip(slots, ability, slot)) return false;
            GameLog.Write(LogCategory.Skills, $"Loadout: {ability.DisplayName} to slot {slot + 1} -> {Describe()}", this);
            if (IsLead) SaveToSession();
            SafeEvent.Raise(Changed, this);
            return true;
        }

        private void SaveToSession()
        {
            List<string> ids = GameSession.Instance.LoadoutAbilityIds;
            ids.Clear();
            foreach (AbilityDefinition a in slots) ids.Add(a != null ? a.Id : "");
        }

        private string Describe()
        {
            var sb = new StringBuilder();
            for (int i = 0; i < SlotCount; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(i + 1).Append(' ').Append(slots[i] != null ? slots[i].DisplayName : "empty");
            }
            return sb.ToString();
        }

        // ---------- F1 ----------

        public string DebugTitle => "Loadout";

        public void AppendDebugInfo(StringBuilder into)
        {
            for (int i = 0; i < SlotCount; i++)
                into.Append("slot ").Append(i + 1).Append(" [").Append(ButtonHint(i)).Append("]: ")
                    .AppendLine(slots[i] != null ? slots[i].DisplayName : "empty");
        }
    }
}
