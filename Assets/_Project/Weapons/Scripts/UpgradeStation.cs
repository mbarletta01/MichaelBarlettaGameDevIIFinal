using System;
using System.Collections.Generic;
using System.Text;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Enemies;
using GarlicGame.Player;
using GarlicGame.Systems;
using GarlicGame.World;
using UnityEngine;

namespace GarlicGame.Weapons
{
    /// <summary>
    /// Hub upgrade spot (Stove pattern): Interact opens UpgradeScreen for the interacting player's bag; spend the
    /// shared material to raise a weapon's tier (shared by the group). Not usable while any enemy has noticed a
    /// player. Rules: WeaponUpgradeRules. Draws nothing (UpgradeStationView, UpgradeScreen).
    /// </summary>
    public class UpgradeStation : MonoBehaviour, IInteractable, IDebugInfo
    {
        public enum Result { Upgraded, MaxTier, NotEnoughMaterial, NotOpen, NoConfig }

        [SerializeField] private string displayName = "Upgrades";
        [SerializeField] private WeaponUpgradeConfig config;
        [Tooltip("Not usable while any enemy has noticed a player. World-object rule.")]
        [SerializeField] private bool waitForCalm = true;

        /// <summary>A station opened (the UI shows it).</summary>
        public static event Action<UpgradeStation> AnyOpened;
        /// <summary>A station closed.</summary>
        public static event Action<UpgradeStation> AnyClosed;
        /// <summary>This station upgraded a weapon: (weapon, new tier). Views pop and play the sound.</summary>
        public event Action<WeaponDefinition, int> Upgraded;

        // Domain reload may be off: forget old listeners each Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticEvents()
        {
            AnyOpened = null;
            AnyClosed = null;
        }

        private bool open;
        private IInteractor user;
        private string message = "";

        public string DisplayName => displayName;
        public WeaponUpgradeConfig Config => config;
        /// <summary>Who is upgrading, while open.</summary>
        public IInteractor User => user;
        /// <summary>Last result ("Not enough material.").</summary>
        public string Message => message;

        public string Prompt => "Upgrade";
        public bool CanInteract => config != null && !HeldBackByFight;
        public bool IsBusy => open;

        private bool HeldBackByFight => waitForCalm && EnemyBase.AnyHasNoticedTarget;

        private void OnValidate() => ConfigAutoAssign.Fill(ref config, this);
        private void Awake() => ConfigAutoAssign.Fill(ref config, this);

        private void OnEnable() => WorldDebugList.Join(this);

        private void OnDisable()
        {
            WorldDebugList.Leave(this);
            Close();
        }

        public void Interact(IInteractor interactor)
        {
            if (open) { Close(); return; }
            if (HeldBackByFight)
            {
                GameLog.Write(LogCategory.State, $"Upgrade station: {name} not usable, enemies are fighting", this);
                return;
            }
            if (interactor?.Inventory == null || config == null) return;
            open = true;
            user = interactor;
            message = "";
            GameLog.Write(LogCategory.State, $"Upgrade station: {interactor.GameObject.name} opened {name} " +
                $"({MaterialOwned} {MaterialName} owned)", this);
            SafeEvent.Raise(AnyOpened, this, this);
        }

        public void CancelInteraction() => Close();

        /// <summary>Leave the station (the UI's Back).</summary>
        public void Close()
        {
            if (!open) return;
            open = false;
            user = null;
            SafeEvent.Raise(AnyClosed, this, this);
        }

        // ---------- What the screen asks ----------

        /// <summary>Weapons the user owns, in bag order.</summary>
        public List<WeaponDefinition> OwnedWeapons() => WeaponLoadoutRules.Owned(user?.Inventory?.Slots);

        /// <summary>Material in the user's bag (shared by the group).</summary>
        public int MaterialOwned => user?.Inventory != null && config != null ? user.Inventory.CountOf(config.Material) : 0;

        public string MaterialName => config != null && config.Material != null ? config.Material.DisplayName : "material";

        public int TierOf(WeaponDefinition weapon) => GameSession.Instance.TierOf(weapon);

        /// <summary>Material for `weapon`'s next tier.</summary>
        public int CostFor(WeaponDefinition weapon) => config != null ? config.CostToNext(TierOf(weapon)) : 0;

        public WeaponUpgradeRules.Check CheckFor(WeaponDefinition weapon) =>
            WeaponUpgradeRules.CanUpgrade(TierOf(weapon), weapon.TierCount, MaterialOwned, config.CostPerStep);

        /// <summary>Spend material, raise the tier. All or nothing.</summary>
        public Result TryUpgrade(WeaponDefinition weapon)
        {
            if (!open || user == null || weapon == null) return Result.NotOpen;
            if (config == null || config.Material == null) return Result.NoConfig;

            int tier = TierOf(weapon);
            int cost = CostFor(weapon);
            Result result = CheckFor(weapon) switch
            {
                WeaponUpgradeRules.Check.MaxTier => Result.MaxTier,
                WeaponUpgradeRules.Check.NotEnoughMaterial => Result.NotEnoughMaterial,
                _ => cost <= 0 || user.Inventory.Remove(config.Material, cost) ? Result.Upgraded : Result.NotEnoughMaterial,
            };

            if (result != Result.Upgraded)
            {
                message = result == Result.MaxTier ? $"{weapon.NameAt(tier)} is at max tier." : $"Needs {cost} {MaterialName}.";
                GameLog.Write(LogCategory.State, $"Upgrade: {weapon.DisplayName} not upgraded ({result}; tier {tier}, " +
                    $"cost {cost}, owned {MaterialOwned})", this);
                return result;
            }

            int next = WeaponUpgradeRules.TierAfter(tier, weapon.TierCount);
            GameSession.Instance.SetTier(weapon, next);
            message = $"{weapon.NameAt(next)}!";
            GameLog.Write(LogCategory.State, $"Upgrade: {weapon.DisplayName} tier {tier} -> {next} ({weapon.NameAt(next)}, " +
                $"x{weapon.DamageMultiplierAt(tier):0.##} -> x{weapon.DamageMultiplierAt(next):0.##} damage) for {cost} " +
                $"{MaterialName}, {MaterialOwned} left", this);
            SafeEvent.Raise(Upgraded, weapon, next, this);
            return result;
        }

        public string DebugTitle => name;

        public void AppendDebugInfo(StringBuilder into)
        {
            into.Append("material: ").Append(MaterialName).Append("   cost per step: ")
                .AppendLine(config != null ? string.Join(", ", config.CostPerStep) : "no config");
            into.Append("in a fight now: ").AppendLine(HeldBackByFight ? "yes, waiting" : "no");
            into.Append("open: ").AppendLine(open ? user?.GameObject.name : "no");
        }
    }
}
