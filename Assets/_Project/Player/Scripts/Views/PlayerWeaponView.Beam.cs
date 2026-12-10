using GarlicGame.Combat;
using GarlicGame.Weapons;
using UnityEngine;

namespace GarlicGame.Player
{
    // PlayerWeaponView, beam: bow heavy laser along its real path. Swells to Beam Flare over Beam Grow Time,
    // holds Beam Hold Time, snaps thin over Beam Shrink Time. Real time. Look only.
    public partial class PlayerWeaponView
    {
        private const int BeamOrder = 14; // over the hit flashes

        private LineRenderer beam;
        private float beamFiredAt = -10f;
        private float beamPeakWidth;
        private Color beamColor;

        private void CreateBeam()
        {
            beam = DebugShapes.CreateLine(transform, "WeaponBeam", look.LineMaterial, BeamOrder, 1f);
            beam.loop = false;
            beam.numCapVertices = 4; // rounded ends read more like light than a flat bar
        }

        private void OnBeamFired(AttackShape line)
        {
            Vector2 half = line.Direction * (line.Size.x * 0.5f);
            beam.positionCount = 2;
            beam.SetPosition(0, line.Center - half);
            beam.SetPosition(1, line.Center + half);
            beamPeakWidth = line.Size.y * look.BeamFlare;
            beamFiredAt = Time.unscaledTime;
            beamColor = look.Tinted(look.BeamColor, ElementInHand);
            UpdateBeam();
        }

        private void UpdateBeam()
        {
            if (beam == null || beam.positionCount == 0) return;
            float age = Time.unscaledTime - beamFiredAt;
            float grow = look.BeamGrowTime, hold = look.BeamHoldTime, shrink = look.BeamShrinkTime;

            float size; // 0..1 of the peak width
            if (age < grow) size = grow > 0f ? age / grow : 1f;
            else if (age < grow + hold) size = 1f;
            else if (age < grow + hold + shrink) size = 1f - (age - grow - hold) / shrink;
            else { HideBeam(); return; }

            beam.widthMultiplier = beamPeakWidth * size;
            Color c = beamColor;
            c.a *= Mathf.Clamp01(size * 1.5f); // stays bright until the very end of the snap
            beam.startColor = c;
            beam.endColor = c;
        }

        private void HideBeam()
        {
            if (beam != null) beam.positionCount = 0;
        }
    }
}
