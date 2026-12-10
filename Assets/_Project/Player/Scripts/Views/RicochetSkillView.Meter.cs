using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Player
{
    // RicochetSkillView, TIMING METER (debug, F2): bottom strip. Middle = the beat. Green = GOOD window, gold = PERFECT.
    // Tick per press by verdict (grey = locked out, red = no press). Average offset off-centre: shift the window.
    public partial class RicochetSkillView
    {
        private struct Judgement
        {
            public float Offset;
            public PlayerRicochetSkill.Verdict Verdict;
        }

        private const int MeterMemory = 10; // presses the meter remembers (display only)
        private readonly List<Judgement> judgements = new List<Judgement>();
        private float meterVisibleUntil = -1f; // real time

        private void ClearMeter()
        {
            judgements.Clear();
            meterVisibleUntil = Time.unscaledTime + look.MeterLinger;
        }

        private void OnJudged(PlayerRicochetSkill.Verdict verdict)
        {
            judgements.Add(new Judgement { Offset = skill.LastJudgedOffset, Verdict = verdict });
            if (judgements.Count > MeterMemory) judgements.RemoveAt(0);
            meterVisibleUntil = Time.unscaledTime + look.MeterLinger;
        }

        private void DrawTimingMeter(RicochetSkillConfig config)
        {
            if (!look.ShowTimingMeter || !DebugGUI.ShowDebugText) return; // a tuning tool: debug text (F2)
            if (!skill.IsTripping && Time.unscaledTime > meterVisibleUntil) return;

            Rect screen = DebugGUI.ScreenArea;
            // Full-window scale, so narrowing shows.
            float range = Mathf.Max(config.WindowBefore, config.WindowAfter) * 2.5f; // seconds shown either side of the beat
            var bar = new Rect(screen.center.x - look.MeterWidth * 0.5f, screen.yMax - 70f, look.MeterWidth, 14f);
            float X(float offset) => bar.x + bar.width * (0.5f + 0.5f * Mathf.Clamp(offset / range, -1f, 1f));

            Color good = look.GoodColor, perfect = look.PerfectColor;
            float before = skill.WindowBeforeNow, after = skill.WindowAfterNow, perfectWindow = skill.PerfectWindowNow;
            DebugGUI.Fill(bar, new Color(0f, 0f, 0f, 0.6f));
            DebugGUI.Fill(new Rect(X(-before), bar.y, Mathf.Max(X(after) - X(-before), 1f), bar.height),
                new Color(good.r, good.g, good.b, 0.35f));
            DebugGUI.Fill(new Rect(X(-perfectWindow), bar.y, Mathf.Max(X(perfectWindow) - X(-perfectWindow), 1f), bar.height),
                new Color(perfect.r, perfect.g, perfect.b, 0.6f));
            DebugGUI.Fill(new Rect(X(0f) - 1f, bar.y - 4f, 2f, bar.height + 8f), Color.white);

            float sum = 0f;
            int counted = 0;
            for (int i = 0; i < judgements.Count; i++)
            {
                Judgement j = judgements[i];
                bool newest = i == judgements.Count - 1;
                DebugGUI.Fill(new Rect(X(j.Offset) - 1.5f, bar.y - (newest ? 9f : 5f), 3f, bar.height + (newest ? 18f : 10f)),
                    VerdictColor(j.Verdict));
                if (j.Verdict == PlayerRicochetSkill.Verdict.Perfect || j.Verdict == PlayerRicochetSkill.Verdict.Good)
                {
                    sum += j.Offset;
                    counted++;
                }
            }

            GUI.Label(new Rect(bar.x, bar.y - 24f, 80f, 20f), "early");
            GUI.Label(new Rect(bar.xMax - 40f, bar.y - 24f, 60f, 20f), "late");
            string text = "Ricochet timing: press to see where it lands";
            if (judgements.Count > 0)
            {
                Judgement last = judgements[judgements.Count - 1];
                text = $"last: {last.Verdict.ToString().ToUpperInvariant()} {PlayerRicochetSkill.OffsetText(last.Offset)}";
                if (counted > 0) text += $"   ·   average of {counted} counted: {PlayerRicochetSkill.OffsetText(sum / counted)}";
            }
            if (skill.IsFighting) text += $"   ·   window {(before + after) * 1000f:0}ms";
            GUI.Label(new Rect(bar.x - 60f, bar.yMax + 6f, bar.width + 120f, 22f), text, DebugGUI.CenteredLabel);
        }

        private Color VerdictColor(PlayerRicochetSkill.Verdict verdict)
        {
            switch (verdict)
            {
                case PlayerRicochetSkill.Verdict.Perfect: return look.PerfectColor;
                case PlayerRicochetSkill.Verdict.Good: return look.GoodColor;
                case PlayerRicochetSkill.Verdict.Early: return look.EarlyColor;
                case PlayerRicochetSkill.Verdict.Locked: return look.LockedColor;
                default: return look.MissColor; // Miss, Late
            }
        }
    }
}
