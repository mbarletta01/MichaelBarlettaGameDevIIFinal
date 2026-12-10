using System.Collections.Generic;
using System.Text;
using GarlicGame.Weapons;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GarlicGame.UI
{
    /// <summary>
    /// The upgrade window: one row per owned weapon (tier now -> next, cost, material owned), dimmed when it can't
    /// be bought, "Max" at the top tier. The selected weapon's damage before / after (first light hit, full-charge
    /// heavy). Opens when an UpgradeStation opens; Back leaves. Rules stay in UpgradeStation / WeaponUpgradeRules.
    /// Pauses the game. Same parts as CraftScreen.
    /// </summary>
    public class UpgradeScreen : UIScreen
    {
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text description;
        [SerializeField] private TMP_Text message;
        [SerializeField] private Transform rows;
        [SerializeField] private UIButtonRow rowPrefab;

        private readonly List<GameObject> built = new List<GameObject>();
        private readonly List<Selectable> buttons = new List<Selectable>();
        private readonly List<WeaponDefinition> rowWeapon = new List<WeaponDefinition>(); // button index -> weapon
        private UpgradeStation station;
        private int selectAfterRebuild;
        private GameObject lastSelected;

        public override Selectable FirstSelected =>
            buttons.Count > 0 ? buttons[Mathf.Clamp(selectAfterRebuild, 0, buttons.Count - 1)] : null;

        private void OnEnable()
        {
            UpgradeStation.AnyOpened += OnStationOpened;
            UpgradeStation.AnyClosed += OnStationClosed;
        }

        private void OnDisable()
        {
            UpgradeStation.AnyOpened -= OnStationOpened;
            UpgradeStation.AnyClosed -= OnStationClosed;
        }

        private void OnStationOpened(UpgradeStation opened)
        {
            station = opened;
            selectAfterRebuild = 0;
            Open();
        }

        private void OnStationClosed(UpgradeStation closed)
        {
            if (closed == station && IsOpen) Close();
        }

        public override void OnOpened() => Rebuild();

        // Leaving by Back or Pause closes the station too.
        public override void OnClosed()
        {
            UpgradeStation leaving = station;
            station = null;
            if (leaving != null && leaving.IsBusy) leaving.Close();
        }

        private void Rebuild()
        {
            foreach (GameObject go in built) Destroy(go);
            built.Clear();
            buttons.Clear();
            rowWeapon.Clear();
            lastSelected = null;
            if (station == null || station.User == null) return;

            title.text = station.DisplayName;
            string owned = $"{station.MaterialName}: {station.MaterialOwned}";
            message.text = string.IsNullOrEmpty(station.Message) ? owned : $"{station.Message}   {owned}";

            List<WeaponDefinition> weapons = station.OwnedWeapons();
            foreach (WeaponDefinition weapon in weapons) AddRow(weapon);
            if (weapons.Count == 0) description.text = "No weapons to upgrade.";

            UINav.Chain(buttons);
            UIRoot.Select(FirstSelected);
            ShowSelected();
        }

        private void AddRow(WeaponDefinition weapon)
        {
            WeaponUpgradeRules.Check check = station.CheckFor(weapon);
            int tier = station.TierOf(weapon);
            string label = check == WeaponUpgradeRules.Check.MaxTier
                ? $"{weapon.NameAt(tier)}   T{tier}   max tier"
                : $"{weapon.NameAt(tier)}   T{tier} -> T{tier + 1}   {station.MaterialOwned}/{station.CostFor(weapon)}";
            string action = check switch
            {
                WeaponUpgradeRules.Check.Ready => "Upgrade",
                WeaponUpgradeRules.Check.MaxTier => "Max",
                _ => "Can't afford",
            };

            UIButtonRow row = Instantiate(rowPrefab, rows);
            int position = buttons.Count;
            row.Bind(label, () => action, () =>
            {
                station.TryUpgrade(weapon);
                selectAfterRebuild = position; // stay on the same line after the list changes
                Rebuild();
            });
            row.SetDimmed(check != WeaponUpgradeRules.Check.Ready);
            built.Add(row.gameObject);
            buttons.Add(row.Button);
            rowWeapon.Add(weapon);
        }

        // Description follows gamepad / key selection.
        private void Update()
        {
            if (!IsOpen || EventSystem.current == null) return;
            if (EventSystem.current.currentSelectedGameObject == lastSelected) return;
            ShowSelected();
        }

        private void ShowSelected()
        {
            lastSelected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            int index = lastSelected != null ? buttons.FindIndex(b => b != null && b.gameObject == lastSelected) : -1;
            if (index < 0 || station == null) return;
            description.text = Describe(rowWeapon[index]);
        }

        // Damage before / after, before the target's defenses.
        private string Describe(WeaponDefinition weapon)
        {
            int tier = station.TierOf(weapon);
            var sb = new StringBuilder(weapon.Description);
            if (sb.Length > 0) sb.Append('\n');

            WeaponUpgradeRules.Check check = station.CheckFor(weapon);
            if (check == WeaponUpgradeRules.Check.MaxTier)
            {
                sb.Append($"Max tier (T{tier}).");
                AppendDamage(sb, weapon, tier, tier);
                return sb.ToString();
            }

            int next = WeaponUpgradeRules.TierAfter(tier, weapon.TierCount);
            sb.Append($"T{tier} -> T{next}: {weapon.NameAt(next)}");
            AppendDamage(sb, weapon, tier, next);
            int cost = station.CostFor(weapon);
            sb.Append($"\nCost: {cost} {station.MaterialName} (you have {station.MaterialOwned})");
            if (check == WeaponUpgradeRules.Check.NotEnoughMaterial)
                sb.Append($"\nCan't afford: {cost - station.MaterialOwned} more needed.");
            return sb.ToString();
        }

        private static void AppendDamage(StringBuilder sb, WeaponDefinition weapon, int from, int to)
        {
            float before = weapon.DamageMultiplierAt(from), after = weapon.DamageMultiplierAt(to);
            AttackMoveSettings light = weapon.LightSteps.Count > 0 ? weapon.LightSteps[0] : null;
            if (light != null) sb.Append('\n').Append(DamageLine("First light hit", light, 0f, before, after, from == to));
            if (weapon.HeavyAttack != null)
                sb.Append('\n').Append(DamageLine("Full-charge heavy", weapon.HeavyAttack, 1f, before, after, from == to));
        }

        private static string DamageLine(string what, AttackMoveSettings move, float power, float before, float after, bool same)
        {
            float now = WeaponUpgradeRules.MoveDamage(move, power, before);
            if (same) return $"{what}: {now:0.#}";
            return $"{what}: {now:0.#} -> {WeaponUpgradeRules.MoveDamage(move, power, after):0.#}";
        }
    }
}
