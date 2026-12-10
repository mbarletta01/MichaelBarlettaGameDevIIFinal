using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Weapons
{
    /// <summary>Placeholder arrow: short line along its path, tinted by its element. Read-only.</summary>
    [RequireComponent(typeof(Arrow))]
    public class ArrowView : MonoBehaviour
    {
        /// <summary>Code-spawned arrows: PlayerWeaponView passes the look.</summary>
        public static WeaponViewConfig Look { get; set; }
        private Arrow arrow;
        private LineRenderer line;

        private void Awake()
        {
            arrow = GetComponent<Arrow>();
            WeaponViewConfig look = Look;
            line = DebugShapes.CreateLine(transform, "ArrowLine", look != null ? look.LineMaterial : null, 14,
                look != null ? look.LineWidth : 0.06f);
            line.loop = false;
            line.positionCount = 2;
            Color color = look != null ? look.Tinted(look.ArrowColor, arrow.Element) : Color.white;
            line.startColor = color;
            line.endColor = color;
        }

        private void LateUpdate()
        {
            Vector2 tip = transform.position;
            line.SetPosition(0, tip - arrow.Direction * (Look != null ? Look.ArrowLength : 0.5f));
            line.SetPosition(1, tip);
        }
    }
}
