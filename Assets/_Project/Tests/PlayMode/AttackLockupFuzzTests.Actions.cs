using System.Collections;
using GarlicGame.Combat;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;

namespace GarlicGame.Tests
{
    // AttackLockupFuzzTests, ACTIONS: the random things the pretend player does. Each is logged to the history.
    public partial class AttackLockupFuzzTests
    {
        private IEnumerator RandomAction()
        {
            KeepEveryoneAlive();
            switch (random.Next(14))
            {
                case 0: case 1: case 12: yield return Walk(TowardEnemy(), Range(0.2f, 1.2f), "walk at enemy"); break;
                case 13: yield return Ricochet(); break;
                case 2: yield return Walk(RandomDirection(), Range(0.1f, 0.6f), "walk"); break;
                case 3: yield return Tap(GamepadButton.West, "tap X"); break;
                case 4: yield return Hold(GamepadButton.West, Range(0.25f, 1.4f), "hold X (heavy)"); break;
                case 5: yield return Tap(GamepadButton.South, "dodge"); break;
                case 6: yield return Hold(GamepadButton.RightShoulder, Range(0.2f, 1.2f), "guard (RB)"); break;
                case 7: case 8: yield return Ricochet(); break;
                case 9: yield return SlotSkill(GamepadButton.East, "slot 1 (B)"); break;
                case 10: yield return SlotSkill(GamepadButton.North, "slot 2 (Y)"); break;
                case 11: yield return Chord(); break;
            }
        }

        /// <summary>Close in (to get hit mid-skill), wind up the ricochet (LB), let go, mash X / LB chasing the beat.</summary>
        private IEnumerator Ricochet()
        {
            if (random.Next(2) == 0) yield return Walk(TowardEnemy(), Range(0.3f, 1f), "close in");
            pad.Stick(TowardEnemy());
            yield return Hold(GamepadButton.LeftShoulder, Range(0.1f, 2.5f), "ricochet wind-up");
            float until = Time.realtimeSinceStartup + Range(0f, 3f);
            while (Time.realtimeSinceStartup < until)
            {
                GamepadButton press = random.Next(3) == 0 ? GamepadButton.LeftShoulder : GamepadButton.West;
                yield return Tap(press, press == GamepadButton.West ? "X during ricochet" : "LB during ricochet");
                yield return WaitReal(Range(0.05f, 0.6f));
            }
            pad.Stick(Vector2.zero);
        }

        private IEnumerator SlotSkill(GamepadButton button, string name)
        {
            if (random.Next(2) == 0) yield return Walk(TowardEnemy(), Range(0.3f, 1f), "close in");
            pad.Stick(TowardEnemy());
            Note($"{name} wind-up");
            pad.Set(button, true);
            yield return WaitReal(Range(0.1f, 2f));
            pad.Set(button, false);
            int presses = random.Next(4);
            for (int i = 0; i < presses; i++)
            {
                yield return WaitReal(Range(0.1f, 0.5f));
                Note($"{name} tap");
                pad.Set(button, true);
                yield return null;
                yield return null;
                pad.Set(button, false);
            }
            pad.Stick(Vector2.zero);
        }

        /// <summary>Two buttons at once, let go apart. Where hand-over bugs hide.</summary>
        private IEnumerator Chord()
        {
            GamepadButton[] buttons = { GamepadButton.West, GamepadButton.South, GamepadButton.East,
                                        GamepadButton.LeftShoulder, GamepadButton.North, GamepadButton.RightShoulder };
            GamepadButton a = buttons[random.Next(buttons.Length)], b = buttons[random.Next(buttons.Length)];
            Note($"chord {a} + {b}");
            pad.Set(a, true);
            pad.Set(b, true);
            yield return WaitReal(Range(0.03f, 0.8f));
            pad.Set(a, false);
            yield return WaitReal(Range(0f, 0.3f));
            pad.Set(b, false);
        }

        // ---------- Buttons ----------

        private IEnumerator Tap(GamepadButton button, string label = null)
        {
            if (label != null) Note(label);
            pad.Set(button, true);
            yield return null;
            yield return null;
            pad.Set(button, false);
            yield return null;
        }

        private IEnumerator Hold(GamepadButton button, float seconds, string label)
        {
            Note($"{label} {seconds:0.00}s");
            pad.Set(button, true);
            yield return WaitReal(seconds);
            pad.Set(button, false);
            yield return null;
        }

        private IEnumerator Walk(Vector2 direction, float seconds, string label)
        {
            Note($"{label} {seconds:0.00}s");
            pad.Stick(direction);
            yield return WaitReal(seconds);
            pad.Stick(Vector2.zero);
        }

        // ---------- World ----------

        /// <summary>Nobody dies: the fight (and the hits) must keep going. Player's Game Over would end the test.</summary>
        private static void KeepEveryoneAlive()
        {
            foreach (Health health in Object.FindObjectsByType<Health>())
                if (!health.IsDead && health.Current < health.Max * 0.5f) health.RestoreFull();
        }

        private Vector2 TowardEnemy()
        {
            Vector2 me = CombatTarget.Lead.transform.position;
            Vector2 best = RandomDirection();
            float bestDistance = float.MaxValue;
            foreach (Health health in Object.FindObjectsByType<Health>())
            {
                if (health.IsDead || health.gameObject == CombatTarget.Lead.gameObject) continue;
                Vector2 offset = (Vector2)health.transform.position - me;
                if (offset.sqrMagnitude < bestDistance) { bestDistance = offset.sqrMagnitude; best = offset.normalized; }
            }
            return best;
        }

        private Vector2 RandomDirection()
        {
            float angle = Range(0f, Mathf.PI * 2f);
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }

        private float Range(float min, float max) => min + (float)random.NextDouble() * (max - min);
    }
}
