using System.Collections.Generic;
using UnityEngine.UI;

namespace GarlicGame.UI
{
    /// <summary>Gamepad / key moves set by hand: Unity's automatic guess skips or jumps in lists.</summary>
    public static class UINav
    {
        /// <summary>Up / down through `items` in order; the ends lead to `above` / `below`. Left / right kept as given.</summary>
        public static void Chain(IList<Selectable> items, Selectable above = null, Selectable below = null)
        {
            for (int i = 0; i < items.Count; i++)
            {
                Navigation nav = items[i].navigation;
                nav.mode = Navigation.Mode.Explicit;
                nav.selectOnUp = i > 0 ? items[i - 1] : above;
                nav.selectOnDown = i < items.Count - 1 ? items[i + 1] : below;
                items[i].navigation = nav;
            }
        }

        /// <summary>
        /// A grid filled row by row, `columns` wide. Up from the top row = `above`; down from a short last row's
        /// neighbour = the last item. No wrapping.
        /// </summary>
        public static void Grid(IList<Selectable> items, int columns, Selectable above = null)
        {
            columns = System.Math.Max(1, columns);
            int count = items.Count;
            for (int i = 0; i < count; i++)
            {
                int column = i % columns;
                bool lastRow = i / columns == (count - 1) / columns;
                items[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = i >= columns ? items[i - columns] : above,
                    selectOnDown = i + columns < count ? items[i + columns] : !lastRow ? items[count - 1] : null,
                    selectOnLeft = column > 0 ? items[i - 1] : null,
                    selectOnRight = column < columns - 1 && i + 1 < count ? items[i + 1] : null,
                };
            }
        }

        /// <summary>Left / right through a row (tabs, footer buttons); up / down to `above` / `below`.</summary>
        public static void Row(IList<Selectable> items, Selectable above = null, Selectable below = null)
        {
            for (int i = 0; i < items.Count; i++)
            {
                items[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = i > 0 ? items[i - 1] : null,
                    selectOnRight = i < items.Count - 1 ? items[i + 1] : null,
                    selectOnUp = above,
                    selectOnDown = below,
                };
            }
        }
    }
}
