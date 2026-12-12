using CoffeePoint.Models;
using CoffeePoint.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace CoffeePoint.Controllers
{
    public class MenuController : Controller
    {
        private readonly IMenuRepository _menuRepo;
        private readonly IIngredientRepository _ingredientRepo;

        public MenuController(IMenuRepository menuRepo, IIngredientRepository ingredientRepo)
        {
            _menuRepo = menuRepo;
            _ingredientRepo = ingredientRepo;
        }

        public async Task<IActionResult> Index(string? category)
        {
            var items = await _menuRepo.GetAllWithRecipesAsync();
            if (!string.IsNullOrWhiteSpace(category))
                items = items.Where(i => i.Category == category).ToList();

            ViewBag.SelectedCategory = category;
            return View(items);
        }

        public async Task<IActionResult> Create()
        {
            ViewBag.Ingredients = await _ingredientRepo.GetAllAsync();
            return View(new MenuItem());
        }

        [HttpPost]
        public async Task<IActionResult> Create(MenuItem model, int? ingredientId, double? requiredAmount)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Ingredients = await _ingredientRepo.GetAllAsync();
                return View(model);
            }

            if (ingredientId.HasValue && requiredAmount.HasValue && requiredAmount.Value > 0)
            {
                model.RecipeItems.Add(new RecipeItem
                {
                    IngredientId = ingredientId.Value,
                    RequiredAmount = requiredAmount.Value
                });
            }

            await _menuRepo.AddAsync(model);
            TempData["Success"] = $"Позицію '{model.Title}' додано до меню.";
            return RedirectToAction(nameof(Index));
        }
    }
}