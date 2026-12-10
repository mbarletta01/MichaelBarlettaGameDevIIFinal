using System;
using System.Collections.Generic;
using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// Every cooking recipe: two ingredients in, an item out. All known from the start (nothing saved).
    /// Order of the two inputs doesn't matter. Rules: CraftingRules. Used by the Stove.
    /// </summary>
    [CreateAssetMenu(fileName = "RecipeBook", menuName = "GarlicGame/Items/Recipe Book")]
    public class RecipeBook : ScriptableObject
    {
        [Serializable]
        public struct Recipe
        {
            public ItemDefinition InputA;
            [Tooltip("Same as Input A = needs two of it.")]
            public ItemDefinition InputB;
            public ItemDefinition Output;
            [Tooltip("How many come out.")]
            [Min(1)] public int Count;
        }

        [SerializeField] private List<Recipe> recipes = new List<Recipe>();

        public IReadOnlyList<Recipe> Recipes => recipes;
    }
}
