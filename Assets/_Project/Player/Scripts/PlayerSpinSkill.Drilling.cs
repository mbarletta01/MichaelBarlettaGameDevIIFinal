using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.World;
using UnityEngine;

namespace GarlicGame.Player
{
    // PlayerSpinSkill, drilling: spinning into soft ground digs a round tunnel.
    //   Each step carves a hole (Drill Padding) here and one step ahead (Drill Lead).
    //   Body passes through soft ground meanwhile (SoftGroundPassThrough): no snagging.
    //   Slower while digging (Drill Speed Multiplier); extra spin cost (Drill Spin Cost Per Second).
    //   Toppling inside is safe: dirt never closes on you.
    public partial class PlayerSpinSkill
    {
        private bool drilling;      // dug last step: dig speed and cost apply
        private int cellsThisDig;

        /// <summary>Digging right now (views, overlay).</summary>
        public bool IsDrilling => Spinning && drilling;

        private void Drill(Vector2 velocity, float dt)
        {
            if (!config.CanDrill) return;
            float radius = BodyRadius + config.DrillPadding;
            int dug = SoftGround.CarveEverywhere(FeetCenter, radius);
            if (velocity.sqrMagnitude > 0.0001f)
                dug += SoftGround.CarveEverywhere(FeetCenter + velocity * (dt * config.DrillLead), radius);

            if (dug > 0 && !drilling)
                GameLog.Write(LogCategory.Skills, $"Spin drilling: speed x{config.DrillSpeedMultiplier:0.##}" +
                    (config.DrillSpinCostPerSecond > 0f ? $", -{config.DrillSpinCostPerSecond * 100f:0}% spin/s" : ""), this);
            if (dug == 0 && drilling) StopDrilling();
            if (dug > 0)
            {
                drilling = true;
                cellsThisDig += dug;
            }
        }

        private void StopDrilling()
        {
            if (drilling) GameLog.Write(LogCategory.Skills, $"Spin out of the ground: dug {cellsThisDig} cells", this);
            drilling = false;
            cellsThisDig = 0;
        }

        protected override void OnStopped() => StopDrilling();
    }
}
