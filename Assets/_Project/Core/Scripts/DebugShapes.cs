using GarlicGame.Systems;
using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>Placeholder LineRenderer shapes for greybox telegraphs. Nothing gameplay depends on them.</summary>
    public static class DebugShapes
    {
        public static LineRenderer CreateLine(Transform parent, string name, Material material, int sortingOrder, float width = 0.06f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.loop = true;
            line.widthMultiplier = width;
            line.numCornerVertices = 2;
            line.sortingLayerID = SortingLayers.Effects; // telegraph lines draw over the world
            line.sortingOrder = sortingOrder;
            line.positionCount = 0;
            line.sharedMaterial = material != null ? material : DefaultMaterial;
            return line;
        }

        private static Material defaultMaterial;

        /// <summary>Default unlit sprite material (no material draws nothing / magenta).</summary>
        public static Material DefaultMaterial
        {
            get
            {
                if (defaultMaterial == null)
                {
                    Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                    if (shader == null) shader = Shader.Find("Sprites/Default");
                    if (shader != null) defaultMaterial = new Material(shader);
                }
                return defaultMaterial;
            }
        }

        /// <summary>Open arc, no line to center (e.g. Shield coverage).</summary>
        public static void DrawArc(LineRenderer line, Vector2 center, Vector2 direction, float radius, float arcDegrees,
            Color color, int segments = 16)
        {
            line.loop = false;
            line.positionCount = segments + 1;
            line.startColor = color;
            line.endColor = color;
            float baseAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            for (int i = 0; i <= segments; i++)
            {
                float a = (baseAngle - arcDegrees * 0.5f + arcDegrees * i / segments) * Mathf.Deg2Rad;
                line.SetPosition(i, center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius);
            }
        }

        public static void DrawCircle(LineRenderer line, Vector2 center, float radius, Color color, int segments = 32)
        {
            line.loop = true;
            line.positionCount = segments;
            line.startColor = color;
            line.endColor = color;
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                line.SetPosition(i, center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius);
            }
        }
    }
}
