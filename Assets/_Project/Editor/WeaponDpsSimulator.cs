using System.Collections.Generic;
using System.Text;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Weapons;
using UnityEditor;
using UnityEngine;

namespace GarlicGame.EditorTools
{
    /// <summary>
    /// GarlicGame > Simulate Weapon DPS: damage per second of every weapon, each tier, plain and with each element,
    /// against the training dummy and the armored dummy. Real DamageCalculator, DamageRules and DoT stacking.
    /// Assumes perfect play on one standing target: lights chained at Chain After, heavies at full charge, no misses,
    /// no arrow flight time. A comparison tool, not a promise. Changes nothing.
    /// </summary>
    public static class WeaponDpsSimulator
    {
        private const float Seconds = 12f;
        private const float OpeningSeconds = 3f; // short fights: does status have time to build?
        private const float Step = 1f / 120f;
        private const string PlainStats = "Assets/_Project/Enemies/Dummies/Data/TrainingDummyStats.asset";
        private const string ArmoredStats = "Assets/_Project/Enemies/Dummies/Data/ArmoredDummyStats.asset";

        private struct Swing
        {
            public float Time;
            public float Damage;
        }

        private struct Result
        {
            public float HitDps, StatusDps;
            public float OpeningStatusDps; // status dps over the first OpeningSeconds only
            public float Total => HitDps + StatusDps;
        }

        [MenuItem("GarlicGame/Simulate Weapon DPS", priority = 24)]
        public static void Run() => Debug.Log(Report());

        public static string Report()
        {
            var weapons = LoadAll<WeaponDefinition>();
            var elements = LoadAll<ElementDefinition>();
            var targets = new List<CombatantStats>
            {
                AssetDatabase.LoadAssetAtPath<CombatantStats>(PlainStats),
                AssetDatabase.LoadAssetAtPath<CombatantStats>(ArmoredStats),
            };
            targets.RemoveAll(t => t == null);
            DamageRules rules = DamageRules.Current;

            var sb = new StringBuilder();
            sb.AppendLine($"[DPS] {Seconds:0}s per run, one standing target, perfect timing. Hit = weapon hits, Status = element ticks.");
            foreach (CombatantStats target in targets)
                sb.AppendLine($"  target {target.name}: armor {target.Armor:0.#} (min {target.ArmorMinDamageFraction:P0} kept)");
            foreach (ElementDefinition element in elements)
            {
                DamageOverTimeConfig dot = element.OnHitDamageOverTime;
                if (dot != null)
                    sb.AppendLine($"  {element.name}: {dot.name} {dot.TickDamage:0.#}/tick every {dot.TickInterval:0.##}s, " +
                                  $"{dot.TickCount} ticks, max {dot.MaxStacks} stacks => ceiling {dot.TickDamage * dot.MaxStacks / dot.TickInterval:0.#} dps");
            }
            sb.AppendLine();
            sb.AppendLine($"weapon  pattern  tier  target            plain | +element: hit + status = total (status share; status in first {OpeningSeconds:0}s)");

            foreach (WeaponDefinition weapon in weapons)
                foreach (bool heavy in new[] { false, true })
                {
                    List<Swing> swings = heavy ? HeavyLoop(weapon) : LightLoop(weapon);
                    if (swings.Count == 0) continue;
                    foreach (int tier in new[] { 1, weapon.TierCount })
                    {
                        float multiplier = weapon.DamageMultiplierAt(tier);
                        foreach (CombatantStats target in targets)
                        {
                            Result plain = Simulate(swings, multiplier, null, null, target, rules);
                            var line = new StringBuilder($"{weapon.name,-7} {(heavy ? "heavy" : "light"),-7} T{tier}   {target.name,-17} {plain.Total,6:0.0}");
                            foreach (ElementDefinition element in elements)
                            {
                                Result with = Simulate(swings, multiplier, element.DamageType, element.OnHitDamageOverTime, target, rules);
                                float share = with.Total > 0f ? with.StatusDps / with.Total : 0f;
                                line.Append($" | {element.DisplayName}: {with.HitDps:0.0} + {with.StatusDps:0.0} = {with.Total:0.0} " +
                                            $"({share:P0}; {with.OpeningStatusDps:0.0})");
                            }
                            sb.AppendLine(line.ToString());
                        }
                    }
                }
            return sb.ToString();
        }

        // Lights chained as early as allowed: next step at windup + active + Chain After. Hit at active start.
        private static List<Swing> LightLoop(WeaponDefinition weapon)
        {
            var swings = new List<Swing>();
            if (weapon.LightSteps.Count == 0) return swings;
            float t = 0f;
            for (int i = 0; t < Seconds; i = (i + 1) % weapon.LightSteps.Count)
            {
                AttackMoveSettings move = weapon.LightSteps[i];
                if (move == null) break;
                swings.Add(new Swing { Time = t + move.Windup, Damage = move.DamageFor(0f) });
                t += move.Windup + move.Active + Mathf.Max(0.01f, move.ChainAfter);
            }
            return swings;
        }

        // Charge to full, release, play out the move, charge again.
        private static List<Swing> HeavyLoop(WeaponDefinition weapon)
        {
            var swings = new List<Swing>();
            ChargedMoveSettings move = weapon.HeavyAttack;
            if (move == null) return swings;
            for (float t = 0f; t < Seconds;)
            {
                float release = t + move.FullChargeTime;
                swings.Add(new Swing { Time = release + move.Windup, Damage = move.DamageFor(1f) });
                t = release + move.Windup + move.Active + move.Recovery;
            }
            return swings;
        }

        /// <summary>Same order as the game: DamageCalculator per hit; DoT stacking as DamageOverTimeReceiver.</summary>
        private static Result Simulate(List<Swing> swings, float multiplier, DamageType type, DamageOverTimeConfig dot,
            CombatantStats target, DamageRules rules)
        {
            float hitTotal = 0f, statusTotal = 0f, openingStatus = 0f;
            int stacks = 0, ticksLeft = 0;
            float untilTick = 0f;
            int next = 0;
            for (float t = 0f; t < Seconds; t += Step)
            {
                while (next < swings.Count && swings[next].Time <= t)
                {
                    var hit = new HitInfo { Damage = swings[next].Damage * multiplier, Type = type };
                    hitTotal += DamageCalculator.Calculate(hit, target, rules);
                    if (dot != null)
                    {
                        if (ticksLeft <= 0) { stacks = 0; untilTick = dot.TickInterval; }
                        stacks = Mathf.Min(stacks + 1, dot.MaxStacks);
                        ticksLeft = dot.TickCount; // count restarts; next tick not delayed
                    }
                    next++;
                }

                if (dot == null || ticksLeft <= 0) continue;
                untilTick -= Step;
                while (untilTick <= 0f && ticksLeft > 0)
                {
                    untilTick += dot.TickInterval;
                    ticksLeft--;
                    var tick = new HitInfo
                    {
                        Damage = dot.TickDamage * stacks, Type = dot.DamageType,
                        IsDamageOverTime = true, ArmorAppliesToDot = dot.ArmorApplies,
                    };
                    float dealt = DamageCalculator.Calculate(tick, target, rules);
                    statusTotal += dealt;
                    if (t < OpeningSeconds) openingStatus += dealt;
                }
            }
            return new Result
            {
                HitDps = hitTotal / Seconds, StatusDps = statusTotal / Seconds, OpeningStatusDps = openingStatus / OpeningSeconds,
            };
        }

        private static List<T> LoadAll<T>() where T : Object
        {
            var list = new List<T>();
            foreach (string guid in AssetDatabase.FindAssets($"t:{typeof(T).Name}"))
            {
                T asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null) list.Add(asset);
            }
            list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return list;
        }
    }
}
