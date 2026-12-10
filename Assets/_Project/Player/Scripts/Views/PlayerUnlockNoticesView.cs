using GarlicGame.Systems;
using GarlicGame.Weapons;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GarlicGame.Player
{
    /// <summary>On-screen notice when this player unlocks a skill or finds a weapon. Draws only.</summary>
    public class PlayerUnlockNoticesView : MonoBehaviour
    {
        [Tooltip("Skill notice. {0} = skill name, {1} = button.")]
        [SerializeField] private string skillText = "New skill: {0} ({1})";
        [Tooltip("Skill unlocked but both slots full. {0} = skill name, {1} = Bag button.")]
        [SerializeField] private string unslottedSkillText = "New skill: {0}! Put it in a slot from the Bag ({1})";
        [Tooltip("Weapon notice. {0} = weapon name.")]
        [SerializeField] private string weaponText = "Found the {0}!";
        [Tooltip("Bag button, for the hint. Empty = 'UI/Bag'.")]
        [SerializeField] private InputActionReference bagAction;

        private PlayerWindUpSkill[] skills = new PlayerWindUpSkill[0];
        private PlayerWeapons weapons;
        private InputAction bag;

        private void OnEnable()
        {
            skills = GetComponents<PlayerWindUpSkill>();
            foreach (PlayerWindUpSkill skill in skills) skill.Unlocked += OnSkillUnlocked;
            weapons = GetComponent<PlayerWeapons>();
            if (weapons != null) weapons.Found += OnWeaponFound;
            bag = PlayerControls.Find(this, bagAction, "UI/Bag");
        }

        private void OnDisable()
        {
            foreach (PlayerWindUpSkill skill in skills) if (skill != null) skill.Unlocked -= OnSkillUnlocked;
            if (weapons != null) weapons.Found -= OnWeaponFound;
        }

        private void OnSkillUnlocked(PlayerWindUpSkill skill)
        {
            if (!skill.isActiveAndEnabled) return; // retired skills stay quiet
            // No slot = no button yet: point at the Bag instead of showing an empty hint.
            string notice = skill.IsEquipped
                ? string.Format(skillText, skill.SkillName, skill.BindingHint)
                : string.Format(unslottedSkillText, skill.SkillName, bag != null ? bag.GetBindingDisplayString() : "Bag");
            GameSession.Instance.ShowNotice(notice);
        }

        private void OnWeaponFound(WeaponDefinition weapon) =>
            GameSession.Instance.ShowNotice(string.Format(weaponText, weapon.DisplayName));
    }
}
