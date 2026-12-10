using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Weapons;
using UnityEngine;

namespace GarlicGame.Player
{
    /// <summary>
    /// Placeholder attack look. Watches PlayerAttack and PlayerWeapons (element).
    ///   hits      fading outline of each area hit (ShapeShown), tinted by the element in hand
    ///   element   burst on each element hit, shaped per element (.Element.cs)
    ///   charging  filling ring (orange when full) + heavy's area preview; body flash at full (.ChargeFlash.cs)
    ///   beam      bow heavy laser (PlayerWeaponView.Beam.cs)
    /// Arrows: ArrowView. Look: WeaponViewConfig.
    /// </summary>
    [RequireComponent(typeof(PlayerAttack))]
    public partial class PlayerWeaponView : MonoBehaviour
    {
        private const int FlashOrder = 13, RingOrder = 12; // draw order among the placeholder lines

        [SerializeField] private WeaponViewConfig look;

        private PlayerAttack attack;
        private PlayerWeapons weapons;
        private LineRenderer ring, preview;
        private readonly List<(LineRenderer line, float shownAt, Color color)> flashes = new List<(LineRenderer, float, Color)>();
        private int nextFlash;

        private void OnValidate() => ConfigAutoAssign.Fill(ref look, this);

        private void Awake()
        {
            ConfigAutoAssign.Fill(ref look, this);
            attack = GetComponent<PlayerAttack>();
            weapons = GetComponent<PlayerWeapons>();
            if (look == null)
            {
                Debug.LogError($"{name}: PlayerWeaponView has no WeaponViewConfig.", this);
                enabled = false;
                return;
            }
            ArrowView.Look = look;
            ring = DebugShapes.CreateLine(transform, "WeaponChargeRing", look.LineMaterial, RingOrder, look.LineWidth);
            preview = DebugShapes.CreateLine(transform, "WeaponHeavyPreview", look.LineMaterial, RingOrder, look.LineWidth);
            for (int i = 0; i < 4; i++) // a few, so quick combos don't cut each other's flash short
                flashes.Add((DebugShapes.CreateLine(transform, "WeaponHitFlash", look.LineMaterial, FlashOrder, look.LineWidth), -10f, look.FlashColor));
            CreateBeam();
        }

        private void OnEnable()
        {
            attack.ShapeShown += OnShapeShown;
            attack.BeamFired += OnBeamFired;
            attack.ChargeFull += OnChargeFull; // .ChargeFlash.cs
            MoveHits.AnyElementHit += OnElementHit; // .Element.cs
        }

        private void OnDisable()
        {
            attack.ShapeShown -= OnShapeShown;
            attack.BeamFired -= OnBeamFired;
            attack.ChargeFull -= OnChargeFull;
            MoveHits.AnyElementHit -= OnElementHit;
            if (ring == null) return;
            HideBeam();
            ring.positionCount = 0;
            preview.positionCount = 0;
            foreach ((LineRenderer line, float _, Color _) in flashes) line.positionCount = 0;
        }

        private void OnShapeShown(AttackShape shape)
        {
            (LineRenderer line, float _, Color _) = flashes[nextFlash];
            Color color = look.Tinted(look.FlashColor, ElementInHand);
            Draw(line, shape, color);
            flashes[nextFlash] = (line, Time.unscaledTime, color); // real time: it plays through the hit's freeze-frame
            nextFlash = (nextFlash + 1) % flashes.Count;
        }

        private void LateUpdate()
        {
            UpdateBeam();
            UpdateChargeFlash();
            for (int i = 0; i < flashes.Count; i++)
            {
                (LineRenderer line, float shownAt, Color c) = flashes[i];
                if (line.positionCount == 0) continue;
                float age = Time.unscaledTime - shownAt;
                if (age >= look.FlashTime) { line.positionCount = 0; continue; }
                c.a *= 1f - age / look.FlashTime;
                line.startColor = c;
                line.endColor = c;
            }

            if (!attack.IsCharging)
            {
                ring.positionCount = 0;
                preview.positionCount = 0;
                return;
            }
            float progress = attack.ChargeProgress;
            Color ringColor = progress >= 1f ? look.FullColor : look.ChargingColor;
            DebugShapes.DrawArc(ring, transform.position, Vector2.up, look.ChargeRingRadius, Mathf.Max(5f, 360f * progress), ringColor, 32);
            AttackShape heavy = attack.HeavyPreview;
            if (heavy.Type == AttackShape.Kind.None) preview.positionCount = 0;
            else Draw(preview, heavy, look.PreviewColor);
        }

        private static void Draw(LineRenderer line, AttackShape shape, Color color)
        {
            switch (shape.Type)
            {
                case AttackShape.Kind.Box:
                case AttackShape.Kind.Line:
                    DrawRectangle(line, shape, color);
                    break;
                case AttackShape.Kind.Circle:
                    if (shape.Degrees >= 359f) DebugShapes.DrawCircle(line, shape.Center, shape.Radius, color);
                    else DebugShapes.DrawArc(line, shape.Center, shape.Direction, shape.Radius, shape.Degrees, color, 24);
                    break;
                case AttackShape.Kind.Cone:
                    DrawCone(line, shape, color);
                    break;
                default:
                    line.positionCount = 0;
                    break;
            }
        }

        private static void DrawRectangle(LineRenderer line, AttackShape shape, Color color)
        {
            Vector2 along = shape.Direction * (shape.Size.x * 0.5f);
            Vector2 across = new Vector2(-shape.Direction.y, shape.Direction.x) * (shape.Size.y * 0.5f);
            line.loop = true;
            line.positionCount = 4;
            line.startColor = color;
            line.endColor = color;
            line.SetPosition(0, shape.Center - along - across);
            line.SetPosition(1, shape.Center + along - across);
            line.SetPosition(2, shape.Center + along + across);
            line.SetPosition(3, shape.Center - along + across);
        }

        /// <summary>Cone outline: origin, edge, arc, other edge.</summary>
        private static void DrawCone(LineRenderer line, AttackShape shape, Color color)
        {
            const int arcPoints = 12;
            line.loop = true;
            line.positionCount = arcPoints + 2;
            line.startColor = color;
            line.endColor = color;
            line.SetPosition(0, shape.Center);
            float baseAngle = Mathf.Atan2(shape.Direction.y, shape.Direction.x) * Mathf.Rad2Deg - shape.Degrees * 0.5f;
            for (int i = 0; i <= arcPoints; i++)
            {
                float a = (baseAngle + shape.Degrees * i / arcPoints) * Mathf.Deg2Rad;
                line.SetPosition(i + 1, shape.Center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * shape.Radius);
            }
        }
    }
}
