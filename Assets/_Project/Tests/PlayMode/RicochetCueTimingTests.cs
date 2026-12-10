using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using GarlicGame.Combat;
using GarlicGame.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace GarlicGame.Tests
{
    /// <summary>
    /// Ricochet cue timing (RicochetSkillView.CueTiming): real fight chains in the tutorial room, auto-perfect on.
    /// Every hit must log one "Ricochet cue" line; the averages go to the Console ([CueTiming]) for the team.
    /// </summary>
    public class RicochetCueTimingTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Rooms/Playtest/PT_01_Tutorial.unity";
        private const int Chains = 3;

        private readonly List<string> cueLines = new List<string>();
        private FuzzPad pad;

        [UnityTest, Timeout(180000)]
        public IEnumerator FightChain_LogsOneCueLinePerHit()
        {
            Application.runInBackground = true;
            Application.logMessageReceived += Collect;
            DebugTools.AutoPerfect = true; // presses for us: long chains, cues still drawn
            try
            {
#if UNITY_EDITOR
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
                float giveUp = Time.realtimeSinceStartup + 10f;
                while (CombatTarget.Lead == null && Time.realtimeSinceStartup < giveUp) yield return null;
                Assert.IsNotNull(CombatTarget.Lead, "No player in " + ScenePath);
                var ricochet = CombatTarget.Lead.GetComponent<PlayerRicochetSkill>();
                pad = new FuzzPad();
                for (int i = 0; i < 10; i++) yield return null;

                int hits = 0;
                ricochet.Bounced += _ => hits++;
                for (int chain = 0; chain < Chains; chain++)
                {
                    Hurtbox enemy = NearestEnemy(CombatTarget.Lead.transform.position);
                    Assert.IsNotNull(enemy, "no enemy to ricochet off");
                    PlaceNear(CombatTarget.Lead.GetComponent<Rigidbody2D>(), enemy.transform.position);
                    yield return WaitReal(0.3f);

                    pad.Stick((enemy.transform.position - CombatTarget.Lead.transform.position).normalized);
                    pad.Set(GamepadButton.LeftShoulder, true);
                    yield return WaitReal(1.8f); // full wind-up
                    pad.Set(GamepadButton.LeftShoulder, false);
                    pad.Stick(Vector2.zero);

                    float end = Time.realtimeSinceStartup + 25f;
                    yield return WaitReal(0.2f);
                    while (ricochet.IsActive && Time.realtimeSinceStartup < end) yield return null;
                    yield return WaitReal(2.5f); // cooldown, energy (a chain may not launch: fine)
                }

                Debug.Log(Summary());
                Assert.Greater(hits, 0, "no ricochet hits landed");
                Assert.AreEqual(hits, cueLines.Count, "one cue line per fight hit");
            }
            finally
            {
                Application.logMessageReceived -= Collect;
                DebugTools.AutoPerfect = false;
                pad?.Remove();
            }
        }

        private void Collect(string message, string stack, LogType type)
        {
            if (message.Contains("Ricochet cue, hit")) cueLines.Add(message);
        }

        private static Hurtbox NearestEnemy(Vector2 from)
        {
            Hurtbox best = null;
            float bestDistance = float.MaxValue;
            foreach (Hurtbox h in Object.FindObjectsByType<Hurtbox>())
            {
                if (h.Team != Team.Enemy || (h.Health != null && h.Health.IsDead)) continue;
                float d = Vector2.Distance(from, h.transform.position);
                if (d < bestDistance) { best = h; bestDistance = d; }
            }
            return best;
        }

        // 2.5 tiles beside the target: inside First Target Range.
        private static void PlaceNear(Rigidbody2D body, Vector2 target)
        {
            body.position = target + Vector2.left * 2.5f;
            body.linearVelocity = Vector2.zero;
        }

        private static IEnumerator WaitReal(float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until) yield return null;
        }

        // ---------- Averages ----------

        private static readonly string[] Cues = { "ring green", "ring gold", "ring lands", "feet touch" };

        /// <summary>Average lead of each cue over the hit, game and real ms, plus how often it showed before the hit.</summary>
        private string Summary()
        {
            var text = new System.Text.StringBuilder($"[CueTiming] {cueLines.Count} hits. Lead before the hit (+ = cue first):");
            foreach (string cue in Cues)
            {
                var pattern = new Regex(Regex.Escape(cue) + @" (\d+)ms \((\d+) real\) (before|after)");
                float game = 0f, real = 0f;
                int seen = 0, withHit = 0;
                foreach (string line in cueLines)
                {
                    Match m = pattern.Match(line);
                    if (!m.Success) { if (line.Contains(cue + " with the hit")) withHit++; continue; }
                    float sign = m.Groups[3].Value == "before" ? 1f : -1f;
                    game += sign * float.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                    real += sign * float.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
                    seen++;
                }
                text.Append($"\n  {cue}: ").Append(seen > 0 ? $"{game / seen:0} ms game, {real / seen:0} ms real" : "-")
                    .Append($" ({seen} before the hit, {withHit} on the hit frame)");
            }
            var after = new Regex(@"lands (-?\d+)ms after the beat");
            float lateSum = 0f;
            int lateCount = 0;
            foreach (string line in cueLines)
            {
                Match m = after.Match(line);
                if (!m.Success) continue;
                lateSum += float.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                lateCount++;
            }
            if (lateCount > 0) text.Append($"\n  hit lands {lateSum / lateCount:0} ms (game) after the scheduled beat");
            if (cueLines.Count > 0) text.Append("\n  sound: ").Append(Regex.Match(cueLines[0], @"beat sound peak .*").Value);
            return text.ToString();
        }
    }
}
