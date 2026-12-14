using CoffeePoint.Models;
using CoffeePoint.Repositories;

namespace CoffeePoint.Services
{
    public class MenuService
    {
        private readonly IMenuRepository _menuRepo;
        private readonly IIngredientRepository _ingredientRepo;

        public MenuService(IMenuRepository menuRepo, IIngredientRepository ingredientRepo)
        {
            _menuRepo = menuRepo;
            _ingredientRepo = ingredientRepo;
        }

        //Розрахунок максимальної кількості порцій, яку можна приготувати з наявних запасів
        public async Task<int> CalculateMaxAvailablePortionsAsync(int menuItemId)
        {
            var menuItem = await _menuRepo.GetByIdWithRecipesAsync(menuItemId);
            if (menuItem == null)
            {
                throw new KeyNotFoundException("Позицію меню не знайдено.");
            }

            if (!menuItem.IsAvailable || menuItem.RecipeItems.Count == 0)
            {
                return 0;
            }

            int maxPortions = int.MaxValue;
            foreach (var recipe in menuItem.RecipeItems)
            {
                var ingredient = recipe.Ingredient ?? await _ingredientRepo.GetByIdAsync(recipe.IngredientId);
                if (ingredient == null || recipe.RequiredAmount <= 0)
                {
                    return 0;
                }

                int possible = (int)Math.Floor(ingredient.StockQuantity / recipe.RequiredAmount + 1e-9);
                if (possible < maxPortions)
                {
                    maxPortions = possible;
                }
            }

            return maxPortions;
        }
    }
}