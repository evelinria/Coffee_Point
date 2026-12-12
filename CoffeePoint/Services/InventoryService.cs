using CoffeePoint.Models;
using CoffeePoint.Repositories;

namespace CoffeePoint.Services
{
    public class InventoryService
    {
        private readonly IIngredientRepository _ingredientRepo;

        public InventoryService(IIngredientRepository ingredientRepo)
        {
            _ingredientRepo = ingredientRepo;
        }

        // Поповнення залишків на складі
        public async Task RestockIngredientAsync(int ingredientId, double addedAmount)
        {
            if (addedAmount <= 0)
                throw new ArgumentException("Кількість поповнення має бути більшою за 0.");

            var ingredient = await _ingredientRepo.GetByIdAsync(ingredientId);
            if (ingredient == null)
                throw new KeyNotFoundException("Інгредієнт не знайдено.");

            ingredient.StockQuantity = Math.Round(ingredient.StockQuantity + addedAmount, 2);
            await _ingredientRepo.UpdateAsync(ingredient);
        }

        // ФІЧА 5: Отримання списку ресурсів із критичним залишком (StockQuantity <= MinThreshold)
        public async Task<List<Ingredient>> GetLowStockAlertsAsync()
        {
            var allIngredients = await _ingredientRepo.GetAllAsync();
            return allIngredients.Where(i => i.StockQuantity <= i.MinThreshold).ToList();
        }
    }
}