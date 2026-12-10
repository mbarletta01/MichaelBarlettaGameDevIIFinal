using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Player;
using GarlicGame.Systems;
using GarlicGame.Weapons;
using UnityEngine.InputSystem;

namespace GarlicGame.UI
{
    /// <summary>
    /// What each equipped square shows for one player: ricochet, weapon, ability slots, dodge, consumable, and
    /// Interact on the shared top button. One place, used by the HUD and the bag's equipped strip. Fills SlotViews;
    /// returns a short F1 word. Watches only.
    /// </summary>
    public class PlayerSquares
    {
        private readonly HudConfig config; // looks of squares with no asset (ricochet, dodge, interact)

        public CombatTarget Player { get; private set; }
        public PlayerRicochetSkill Ricochet { get; private set; }
        public PlayerLoadout Loadout { get; private set; }
        public PlayerWeapons Weapons { get; private set; }
        public PlayerInteractor Interactor { get; private set; }
        public ConsumableSlot Consumable { get; private set; }
        public InputAction AttackAction { get; private set; }
        public InputAction DodgeAction { get; private set; }
        public InputAction ConsumableAction { get; private set; }

        public PlayerSquares(HudConfig config) => this.config = config;

        public void Bind(CombatTarget target)
        {
            Player = target;
            Ricochet = target != null ? target.GetComponent<PlayerRicochetSkill>() : null;
            Loadout = target != null ? target.GetComponent<PlayerLoadout>() : null;
            Weapons = target != null ? target.GetComponent<PlayerWeapons>() : null;
            Interactor = target != null ? target.GetComponent<PlayerInteractor>() : null;
            Consumable = target != null ? target.GetComponent<ConsumableSlot>() : null;
            AttackAction = target != null ? PlayerControls.Find(target, null, "Player/Attack") : null;
            DodgeAction = target != null ? PlayerControls.Find(target, null, "Player/Dodge") : null;
            ConsumableAction = Consumable != null ? Consumable.Button : target != null ? PlayerControls.Find(target, null, "Player/Consumable") : null;
        }

        // ---------- Squares. Each returns a short word for F1; empty squares come back with "empty" ----------

        /// <summary>Ricochet: dim (no energy), wipe (cooldown), bright (ready), highlight (running).</summary>
        public string FillRicochet(SlotView slot)
        {
            slot.SetBadge(Ricochet != null ? ButtonBadge.For(Ricochet.Button) : Badge.None);
            if (Ricochet == null || !Ricochet.isActiveAndEnabled || !Ricochet.IsUnlocked || !Ricochet.IsEquipped)
            {
                ShowEmpty(slot);
                return Ricochet == null ? "empty" : "locked";
            }
            slot.Show(config.RicochetIcon, config.RicochetColor, config.RicochetTag);
            return ShowSkillState(slot, Ricochet);
        }

        /// <summary>Weapon in hand: its current tier's icon, element mark in the corner. No cooldown, no cost.</summary>
        public string FillWeapon(SlotView slot)
        {
            slot.SetBadge(ButtonBadge.For(AttackAction));
            var weapon = Weapons != null ? Weapons.Current : null;
            if (weapon == null)
            {
                ShowEmpty(slot);
                slot.HideMark();
                return "empty";
            }
            int tier = Weapons.CurrentTier;
            slot.Show(weapon.IconAt(tier), weapon.PlaceholderColor, weapon.ShortTag);
            ShowElement(slot, Weapons.CurrentElement);
            ResetStates(slot);
            ElementDefinition element = Weapons.CurrentElement;
            return element != null ? $"{weapon.NameAt(tier)} + {element.DisplayName}" : weapon.NameAt(tier);
        }

        /// <summary>Element mark on a weapon square: icon, else its letter on its colour. Null hides.</summary>
        public static void ShowElement(SlotView slot, ElementDefinition element)
        {
            if (element == null) slot.HideMark();
            else slot.SetMark(element.Icon, element.Color, element.ShortTag.Substring(0, 1));
        }

        /// <summary>Fixed dodge symbol.</summary>
        public string FillDodge(SlotView slot)
        {
            slot.SetBadge(ButtonBadge.For(DodgeAction));
            if (DodgeAction == null)
            {
                ShowEmpty(slot);
                return "empty";
            }
            slot.Show(config.DodgeIcon, config.DodgeColor, config.DodgeTag);
            ResetStates(slot);
            return "dodge";
        }

        /// <summary>Loadout slot `index`. A locked ability shows as empty.</summary>
        public string FillAbility(SlotView slot, int index)
        {
            AbilityDefinition ability = Loadout != null && index < Loadout.SlotCount ? Loadout.Slots[index] : null;
            PlayerWindUpSkill skill = ability != null ? Loadout.SkillFor(ability) : null;
            slot.SetBadge(ButtonBadge.For(Loadout != null ? Loadout.SlotAction(index) : null));
            if (skill == null || !skill.isActiveAndEnabled || !skill.IsUnlocked)
            {
                ShowEmpty(slot);
                return ability == null ? "empty" : $"{ability.DisplayName} (locked)";
            }
            slot.Show(ability.Icon, ability.PlaceholderColor, ability.ShortTag);
            return $"{ability.DisplayName}: {ShowSkillState(slot, skill)}";
        }

        /// <summary>Prompt up (no menu open) and slot 2 shares a control with Interact (Y): the top button is Interact now.</summary>
        public bool InteractSharesTop =>
            Interactor != null && Interactor.HasPrompt && Loadout != null &&
            (UIRoot.Current == null || !UIRoot.Current.AnyOpen) &&
            ActionControls.Share(Loadout.SlotAction(1), Interactor.InteractAction);

        /// <summary>Interact symbol (top square while InteractSharesTop).</summary>
        public void FillInteract(SlotView slot)
        {
            slot.Show(config.InteractIcon, config.InteractColor, config.InteractTag);
            ResetStates(slot);
            slot.SetHighlighted(true);
            slot.SetBadge(ButtonBadge.For(Interactor != null ? Interactor.InteractAction : null));
        }

        /// <summary>The assigned item + how many are in the bag; 0 left = dimmed, still assigned.</summary>
        public string FillConsumable(SlotView slot)
        {
            slot.SetBadge(ButtonBadge.For(ConsumableAction));
            ConsumableSlotRules.Look look = Consumable != null ? Consumable.Look : ConsumableSlotRules.Look.Empty;
            if (look == ConsumableSlotRules.Look.Empty)
            {
                ShowEmpty(slot);
                return "empty";
            }
            ItemDefinition item = Consumable.Item;
            int count = Consumable.Count;
            slot.Show(item.Icon, item.PlaceholderColor, item.ShortTag);
            slot.SetHighlighted(false);
            slot.SetCooldown(0f);
            slot.SetCount(count);
            slot.SetDimmed(look == ConsumableSlotRules.Look.OutOfStock);
            return $"{item.DisplayName} x{count}";
        }

        // ---------- Shared bits ----------

        /// <summary>Wipe / dim / highlight from a skill. Returns a short F1 word.</summary>
        public static string ShowSkillState(SlotView slot, PlayerWindUpSkill skill)
        {
            bool running = skill.IsRunning;
            float total = skill.CooldownTotal;
            float cooldown = !running && total > 0f ? skill.CooldownRemaining / total : 0f;
            bool dim = !running && cooldown <= 0f && !skill.CanAffordLaunch;
            slot.SetHighlighted(running);
            slot.SetCooldown(cooldown);
            slot.SetDimmed(dim);
            slot.SetCount(-1);
            return running ? "running" : cooldown > 0f ? $"cooldown {skill.CooldownRemaining:0.0}s" : dim ? "needs energy" : "ready";
        }

        public static void ShowEmpty(SlotView slot)
        {
            slot.ShowEmpty();
            ResetStates(slot);
        }

        public static void ResetStates(SlotView slot)
        {
            slot.SetHighlighted(false);
            slot.SetCooldown(0f);
            slot.SetDimmed(false);
            slot.SetCount(-1);
        }
    }
}
