using System.Collections.Generic;
using UnityEngine;

namespace GarlicGame.Systems
{
    /// <summary>
    /// Window sizes for Options: whole multiples of the pixel-art screen that fit the monitor, so pixels stay crisp.
    /// Fullscreen always uses the monitor's own size. Rules only; PlayerOptions stores and applies the pick.
    /// </summary>
    public static class DisplayResolutions
    {
        /// <summary>Pixel-art screen size; matches CameraConfig's Reference Resolution.</summary>
        public static readonly Vector2Int PixelArtScreen = new Vector2Int(640, 360);

        /// <summary>Multiples smaller than the monitor, largest first. Never empty.</summary>
        public static List<Vector2Int> WindowSizes(Vector2Int monitor, Vector2Int baseSize)
        {
            var sizes = new List<Vector2Int>();
            if (baseSize.x > 0 && baseSize.y > 0)
            {
                int most = Mathf.Min(monitor.x / baseSize.x, monitor.y / baseSize.y);
                for (int k = most; k >= 1; k--)
                {
                    Vector2Int size = baseSize * k;
                    if (size != monitor) sizes.Add(size); // monitor-sized window hides under the taskbar
                }
            }
            if (sizes.Count == 0) sizes.Add(baseSize);
            return sizes;
        }

        /// <summary>The size to use: the pick if it still fits, else the largest that does (also the default).</summary>
        public static Vector2Int Resolve(Vector2Int picked, List<Vector2Int> sizes) =>
            sizes.Contains(picked) ? picked : sizes[0];

        /// <summary>The next smaller size, wrapping back to the largest.</summary>
        public static Vector2Int Next(Vector2Int current, List<Vector2Int> sizes)
        {
            int index = sizes.IndexOf(Resolve(current, sizes));
            return sizes[(index + 1) % sizes.Count];
        }

        public static string Describe(Vector2Int size) => $"{size.x} x {size.y}";
    }
}
