using System.Collections.Generic;
using GarlicGame.Systems;
using Recipe = GarlicGame.Data.RecipeBook.Recipe;

namespace GarlicGame.Data
{
    public enum CraftResult { Crafted, MissingIngredients, NoRoom, BadRecipe }

    /// <summary>
    /// Cooking rules, tested. Lookup ignores input order. Crafting is all-or-nothing: missing ingredients or no room
    /// for the result = the bag is left as it was. The same item twice needs two of it.
    /// </summary>
    public static class CraftingRules
    {
        public static bool IsValid(Recipe recipe) =>
            recipe.InputA != null && recipe.InputB != null && recipe.Output != null && recipe.Count >= 1;

        /// <summary>Recipe uses exactly these two, in either order.</summary>
        public static bool Matches(Recipe recipe, ItemDefinition a, ItemDefinition b) =>
            IsValid(recipe) &&
            ((recipe.InputA == a && recipe.InputB == b) || (recipe.InputA == b && recipe.InputB == a));

        /// <summary>Index of the recipe for these two ingredients, or -1.</summary>
        public static int Find(IReadOnlyList<Recipe> recipes, ItemDefinition a, ItemDefinition b)
        {
            if (recipes == null) return -1;
            for (int i = 0; i < recipes.Count; i++)
                if (Matches(recipes[i], a, b)) return i;
            return -1;
        }

        /// <summary>How many of `item` the recipe takes: 2 if both inputs, 1 if one, else 0.</summary>
        public static int Need(Recipe recipe, ItemDefinition item) =>
            (recipe.InputA == item ? 1 : 0) + (recipe.InputB == item ? 1 : 0);

        public static bool HasIngredients(InventoryModel bag, Recipe recipe) =>
            bag != null && IsValid(recipe) &&
            bag.Has(recipe.InputA, Need(recipe, recipe.InputA)) &&
            bag.Has(recipe.InputB, Need(recipe, recipe.InputB));

        /// <summary>Cook once. Anything but Crafted = the bag is unchanged.</summary>
        public static CraftResult TryCraft(InventoryModel bag, Recipe recipe)
        {
            if (bag == null || !IsValid(recipe)) return CraftResult.BadRecipe;
            if (!HasIngredients(bag, recipe)) return CraftResult.MissingIngredients;

            bool same = recipe.InputA == recipe.InputB;
            if (same) bag.Remove(recipe.InputA, 2);
            else { bag.Remove(recipe.InputA, 1); bag.Remove(recipe.InputB, 1); }

            // Taking the ingredients may free a slot, so try for real; undo if the result doesn't fit.
            int leftOver = bag.Add(recipe.Output, recipe.Count);
            if (leftOver == 0) return CraftResult.Crafted;

            int added = recipe.Count - leftOver;
            if (added > 0) bag.Remove(recipe.Output, added);
            if (same) bag.Add(recipe.InputA, 2);
            else { bag.Add(recipe.InputA, 1); bag.Add(recipe.InputB, 1); }
            return CraftResult.NoRoom;
        }
    }
}
