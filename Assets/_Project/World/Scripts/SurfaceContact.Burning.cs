using System.Text;
using GarlicGame.Combat;
using GarlicGame.Data;

namespace GarlicGame.World
{
    /// <summary>Hot floors: standing on one keeps re-applying its damage over time (stovetop, oven).</summary>
    public partial class SurfaceContact
    {
        private Hurtbox hurtbox;      // the burn lands here; none = can't burn
        private float untilNextBurn;
        private DamageOverTimeConfig lastBurn; // for F1 after stepping off

        private void TickBurn(float dt)
        {
            DamageOverTimeConfig burn = Current != null ? Current.Definition.DamageOverTime : null;
            if (burn == null || hurtbox == null) return;

            untilNextBurn -= dt;
            if (untilNextBurn > 0f) return;
            untilNextBurn = Current.Definition.ReapplyInterval;
            lastBurn = burn;
            hurtbox.ApplyDamageOverTime(burn, Team.World); // stacks up the longer you stand
        }

        private static string BurnNote(SurfaceDefinition definition) =>
            definition.DamageOverTime != null
                ? $"; burns: {definition.DamageOverTime.name} every {definition.ReapplyInterval:0.##}s"
                : "";

        private void AppendBurnInfo(StringBuilder into)
        {
            if (lastBurn == null || hurtbox == null) return;
            int stacks = hurtbox.DamageOverTimeStacks(lastBurn);
            if (stacks > 0) into.Append("burning: ").Append(lastBurn.name).Append(" ×").Append(stacks).AppendLine();
        }
    }
}
