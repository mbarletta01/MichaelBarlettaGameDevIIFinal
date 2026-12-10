using System;
using System.Collections.Generic;

namespace GarlicGame.Data
{
    /// <summary>Splits a coin total into pieces: largest first, at most `maxPieces`, always summing to the total.</summary>
    public static class CoinSplitRules
    {
        /// <summary>Fills `pieces`. Leftover past the cap goes on the first (largest) piece.</summary>
        public static void Split(int total, IReadOnlyList<int> pieceValues, int maxPieces, List<int> pieces)
        {
            pieces.Clear();
            if (total <= 0) return;
            maxPieces = Math.Max(1, maxPieces);

            var values = new List<int>();
            if (pieceValues != null)
                foreach (int v in pieceValues)
                    if (v > 0 && !values.Contains(v)) values.Add(v);
            values.Sort((a, b) => b.CompareTo(a)); // largest first

            int left = total;
            foreach (int value in values)
                while (left >= value && pieces.Count < maxPieces)
                {
                    pieces.Add(value);
                    left -= value;
                }

            if (left <= 0) return;
            // Cap reached, or no piece small enough: the rest rides on the biggest piece.
            if (pieces.Count == 0) pieces.Add(left);
            else pieces[0] += left;
        }
    }
}
