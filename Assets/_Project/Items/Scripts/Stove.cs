using System;
using System.Text;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Enemies;
using GarlicGame.World;
using UnityEngine;

namespace GarlicGame.Systems
{
    /// <summary>
    /// Cooking spot: Interact opens the recipe list (CraftScreen) for the interacting player's bag.
    /// Not usable while any enemy has noticed a player (world-object rule). Rules: CraftingRules. Draws nothing.
    /// </summary>
    public class Stove : MonoBehaviour, IInteractable, IDebugInfo
    {
        [SerializeField] private string displayName = "Stove";
        [SerializeField] private RecipeBook recipes;
        [Tooltip("Not usable while any enemy has noticed a player. World-object rule.")]
        [SerializeField] private bool waitForCalm = true;

        /// <summary>A stove opened (the UI shows it).</summary>
        public static event Action<Stove> AnyOpened;
        /// <summary>A stove closed.</summary>
        public static event Action<Stove> AnyClosed;
        /// <summary>(stove, recipe cooked, cook).</summary>
        public static event Action<Stove, RecipeBook.Recipe, IInteractor> AnyCooked;

        private bool open;
        private IInteractor cook;
        private string message = "";

        public string DisplayName => displayName;
        public RecipeBook Recipes => recipes;
        /// <summary>Who is cooking, while open.</summary>
        public IInteractor Cook => cook;
        /// <summary>Last result ("Missing ingredients.").</summary>
        public string Message => message;

        public string Prompt => "Cook";
        public bool CanInteract => recipes != null && !HeldBackByFight;
        public bool IsBusy => open;

        private bool HeldBackByFight => waitForCalm && EnemyBase.AnyHasNoticedTarget;

        private void OnValidate() => ConfigAutoAssign.Fill(ref recipes, this);
        private void Awake() => ConfigAutoAssign.Fill(ref recipes, this);

        private void OnEnable() => WorldDebugList.Join(this);

        private void OnDisable()
        {
            WorldDebugList.Leave(this);
            Close();
        }

        public void Interact(IInteractor interactor)
        {
            if (open) { Close(); return; }
            if (HeldBackByFight)
            {
                GameLog.Write(LogCategory.State, $"Stove: {name} not usable, enemies are fighting", this);
                return;
            }
            if (interactor?.Inventory == null || recipes == null) return;
            open = true;
            cook = interactor;
            message = "";
            GameLog.Write(LogCategory.State, $"Stove: {interactor.GameObject.name} opened {name} ({recipes.Recipes.Count} recipes)", this);
            SafeEvent.Raise(AnyOpened, this, this);
        }

        public void CancelInteraction() => Close();

        /// <summary>Leave the stove (the UI's Back).</summary>
        public void Close()
        {
            if (!open) return;
            open = false;
            cook = null;
            SafeEvent.Raise(AnyClosed, this, this);
        }

        /// <summary>Cook recipe `index` once with the cook's bag. All or nothing.</summary>
        public CraftResult CookRecipe(int index)
        {
            if (!open || cook == null || recipes == null || index < 0 || index >= recipes.Recipes.Count)
                return CraftResult.BadRecipe;

            RecipeBook.Recipe recipe = recipes.Recipes[index];
            CraftResult result = CraftingRules.TryCraft(cook.Inventory, recipe);
            string output = recipe.Output != null ? recipe.Output.DisplayName : "nothing";
            message = result switch
            {
                CraftResult.Crafted => $"Made {output}{(recipe.Count > 1 ? $" x{recipe.Count}" : "")}.",
                CraftResult.MissingIngredients => "Missing ingredients.",
                CraftResult.NoRoom => "No room in the bag.",
                _ => "That recipe is broken (see console).",
            };
            GameLog.Write(LogCategory.State, $"Stove: {cook.GameObject.name} cooked {output} -> {result}", this);
            if (result == CraftResult.Crafted) SafeEvent.Raise(AnyCooked, this, recipe, cook, this);
            return result;
        }

        public string DebugTitle => name;

        public void AppendDebugInfo(StringBuilder into)
        {
            into.Append("recipes: ").AppendLine(recipes != null ? recipes.Recipes.Count.ToString() : "none");
            into.Append("in a fight now: ").AppendLine(HeldBackByFight ? "yes, waiting" : "no");
            into.Append("open: ").AppendLine(open ? cook?.GameObject.name : "no");
        }
    }
}
