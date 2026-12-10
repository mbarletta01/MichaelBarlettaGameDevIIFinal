using System.Collections.Generic;
using System.Text;
using GarlicGame.Data;
using GarlicGame.Systems;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GarlicGame.UI
{
    /// <summary>
    /// The cooking window: every recipe with have / need counts, dimmed when ingredients are missing, the selected
    /// result's description, the last result. Opens when a Stove opens; Back leaves. Rules stay in Stove / CraftingRules.
    /// Uses the interacting player's bag. Pauses the game.
    /// </summary>
    public class CraftScreen : UIScreen
    {
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text description;
        [SerializeField] private TMP_Text message;
        [SerializeField] private Transform rows;
        [SerializeField] private UIButtonRow rowPrefab;

        private readonly List<GameObject> built = new List<GameObject>();
        private readonly List<Selectable> buttons = new List<Selectable>();
        private readonly List<int> rowRecipe = new List<int>(); // button index -> recipe index
        private Stove stove;
        private int selectAfterRebuild;
        private GameObject lastSelected;

        public override Selectable FirstSelected =>
            buttons.Count > 0 ? buttons[Mathf.Clamp(selectAfterRebuild, 0, buttons.Count - 1)] : null;

        private void OnEnable()
        {
            Stove.AnyOpened += OnStoveOpened;
            Stove.AnyClosed += OnStoveClosed;
        }

        private void OnDisable()
        {
            Stove.AnyOpened -= OnStoveOpened;
            Stove.AnyClosed -= OnStoveClosed;
        }

        private void OnStoveOpened(Stove opened)
        {
            stove = opened;
            selectAfterRebuild = 0;
            Open();
        }

        private void OnStoveClosed(Stove closed)
        {
            if (closed == stove && IsOpen) Close();
        }

        public override void OnOpened() => Rebuild();

        // Leaving by Back or Pause closes the stove too.
        public override void OnClosed()
        {
            Stove leaving = stove;
            stove = null;
            if (leaving != null && leaving.IsBusy) leaving.Close();
        }

        private void Rebuild()
        {
            foreach (GameObject go in built) Destroy(go);
            built.Clear();
            buttons.Clear();
            rowRecipe.Clear();
            lastSelected = null;
            if (stove == null || stove.Cook == null || stove.Recipes == null) return;

            title.text = stove.DisplayName;
            message.text = stove.Message;
            InventoryModel bag = stove.Cook.Inventory;

            IReadOnlyList<RecipeBook.Recipe> recipes = stove.Recipes.Recipes;
            for (int i = 0; i < recipes.Count; i++)
            {
                RecipeBook.Recipe recipe = recipes[i];
                if (!CraftingRules.IsValid(recipe)) continue;
                bool ready = CraftingRules.HasIngredients(bag, recipe);
                Row(i, RowLabel(recipe, bag), ready ? "Cook" : "Missing", dimmed: !ready);
            }

            UINav.Chain(buttons);
            UIRoot.Select(FirstSelected);
            ShowSelected();
        }

        // "Item x2   A 1/1  B 0/1"; the same item twice shows once with need 2.
        private static string RowLabel(RecipeBook.Recipe recipe, InventoryModel bag)
        {
            var sb = new StringBuilder();
            sb.Append(recipe.Output.DisplayName);
            if (recipe.Count > 1) sb.Append(" x").Append(recipe.Count);
            sb.Append("   ").Append(Ingredient(recipe, recipe.InputA, bag));
            if (recipe.InputB != recipe.InputA) sb.Append("  ").Append(Ingredient(recipe, recipe.InputB, bag));
            return sb.ToString();
        }

        private static string Ingredient(RecipeBook.Recipe recipe, ItemDefinition item, InventoryModel bag) =>
            $"{item.DisplayName} {bag.CountOf(item)}/{CraftingRules.Need(recipe, item)}";

        private void Row(int recipeIndex, string label, string action, bool dimmed)
        {
            UIButtonRow row = Instantiate(rowPrefab, rows);
            int position = buttons.Count;
            row.Bind(label, () => action, () =>
            {
                stove.CookRecipe(recipeIndex);
                selectAfterRebuild = position; // stay on the same line after the list changes
                Rebuild();
            });
            row.SetDimmed(dimmed);
            built.Add(row.gameObject);
            buttons.Add(row.Button);
            rowRecipe.Add(recipeIndex);
        }

        // Description follows gamepad / key selection.
        private void Update()
        {
            if (!IsOpen || EventSystem.current == null) return;
            if (EventSystem.current.currentSelectedGameObject == lastSelected) return;
            ShowSelected();
        }

        private void ShowSelected()
        {
            lastSelected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            int index = lastSelected != null ? buttons.FindIndex(b => b != null && b.gameObject == lastSelected) : -1;
            if (index < 0 || stove == null || stove.Recipes == null) { description.text = ""; return; }
            description.text = Describe(stove.Recipes.Recipes[rowRecipe[index]].Output);
        }

        private static string Describe(ItemDefinition item)
        {
            var sb = new StringBuilder(item.Description);
            if (item is ConsumableItem consumable)
            {
                if (consumable.HealAmount > 0f) Line(sb, $"Heals {consumable.HealAmount:0.#}");
                foreach (ItemEffect effect in consumable.Effects)
                    if (effect != null) Line(sb, effect.Describe());
            }
            return sb.ToString();
        }

        private static void Line(StringBuilder sb, string text)
        {
            if (sb.Length > 0) sb.Append('\n');
            sb.Append(text);
        }
    }
}
