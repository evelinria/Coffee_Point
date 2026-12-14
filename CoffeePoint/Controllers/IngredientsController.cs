using CoffeePoint.Models;
using CoffeePoint.Repositories;
using CoffeePoint.Services;
using Microsoft.AspNetCore.Mvc;

namespace CoffeePoint.Controllers
{
    public class IngredientsController : Controller
    {
        private readonly IIngredientRepository _repo;
        private readonly InventoryService _service;

        public IngredientsController(IIngredientRepository repo, InventoryService service)
        {
            _repo = repo;
            _service = service;
        }

        public async Task<IActionResult> Index()
        {
            var items = await _repo.GetAllAsync();
            return View(items);
        }

        public IActionResult Create() => View(new Ingredient());

        [HttpPost]
        public async Task<IActionResult> Create(Ingredient model)
        {
            if (!ModelState.IsValid)
                return View(model);

            await _repo.AddAsync(model);
            TempData["Success"] = $"Інгредієнт '{model.Name}' успішно додано.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Restock(int id, double amount)
        {
            try
            {
                await _service.RestockIngredientAsync(id, amount);
                TempData["Success"] = "Запас успішно поповнено.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }
        public async Task<IActionResult> Edit(int id)
        {
            var item = await _repo.GetByIdAsync(id);
            return item == null ? NotFound() : View(item);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, Ingredient model, [FromServices] IMenuRepository menuRepo)
        {
            var item = await _repo.GetByIdAsync(id);
            if (item == null) return NotFound();

            if (item.Unit != model.Unit && await IsUsedAsync(id, menuRepo))
                ModelState.AddModelError("Unit", "Не можна змінити одиницю виміру: інгредієнт використовується в рецептах.");

            if (!ModelState.IsValid) return View(model);

            item.Name = model.Name;
            item.Unit = model.Unit;
            item.StockQuantity = model.StockQuantity;
            item.MinThreshold = model.MinThreshold;
            await _repo.UpdateAsync(item);
            TempData["Success"] = $"Інгредієнт '{item.Name}' оновлено.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id, [FromServices] IMenuRepository menuRepo)
        {
            if (await IsUsedAsync(id, menuRepo))
                TempData["Error"] = "Не можна видалити інгредієнт, який використовується в рецептах.";
            else
            {
                await _repo.DeleteAsync(id);
                TempData["Success"] = "Інгредієнт видалено.";
            }
            return RedirectToAction(nameof(Index));
        }

        private static async Task<bool> IsUsedAsync(int ingredientId, IMenuRepository menuRepo) =>
            (await menuRepo.GetAllWithRecipesAsync())
                .Any(m => m.RecipeItems.Any(r => r.IngredientId == ingredientId));
    }
}