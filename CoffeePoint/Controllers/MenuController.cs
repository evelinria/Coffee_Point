using CoffeePoint.Models;
using CoffeePoint.Repositories;
using Microsoft.AspNetCore.Mvc;
using CoffeePoint.Services;

namespace CoffeePoint.Controllers
{
    public class MenuController : Controller
    {
        private readonly IMenuRepository _menuRepo;
        private readonly IIngredientRepository _ingredientRepo;
        private readonly MenuService _menuService;

        public MenuController(IMenuRepository menuRepo, IIngredientRepository ingredientRepo, MenuService menuService)
        {
            _menuRepo = menuRepo;
            _ingredientRepo = ingredientRepo;
            _menuService = menuService;
        }

        public async Task<IActionResult> Index(string? category)
        {
            var items = await _menuRepo.GetAllWithRecipesAsync();
            if (!string.IsNullOrWhiteSpace(category))
                items = items.Where(i => i.Category == category).ToList();

            var portions = new Dictionary<int, int>();
            foreach (var item in items)
                portions[item.Id] = await _menuService.CalculateMaxAvailablePortionsAsync(item.Id);
            ViewBag.Portions = portions;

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
            if (ingredientId.HasValue && !(requiredAmount > 0))
            {
                ModelState.AddModelError("", "Витрата на порцію має бути більшою за 0.");
            }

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
        public async Task<IActionResult> Edit(int id)
        {
            var item = await _menuRepo.GetByIdWithRecipesAsync(id);
            if (item == null) return NotFound();
            ViewBag.Ingredients = await _ingredientRepo.GetAllAsync();
            ViewBag.Recipe = item.RecipeItems.ToList();
            return View(item);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, MenuItem model, Dictionary<int, double> amounts,
            int? ingredientId, double? requiredAmount, [FromServices] IOrderRepository orderRepo)
        {
            var item = await _menuRepo.GetByIdWithRecipesAsync(id);
            if (item == null) return NotFound();

            bool recipeChanged = ingredientId.HasValue ||
                item.RecipeItems.Any(r => amounts.TryGetValue(r.Id, out var a) && a != r.RequiredAmount);

            if (amounts.Values.Any(a => a <= 0) || (ingredientId.HasValue && !(requiredAmount > 0)))
                ModelState.AddModelError("", "Витрата на порцію має бути більшою за 0.");

            if (ingredientId.HasValue && item.RecipeItems.Any(r => r.IngredientId == ingredientId))
                ModelState.AddModelError("", "Цей інгредієнт уже є в рецепті.");

            //Скасування замовлення повертає інгредієнти за поточним рецептом
            if (recipeChanged && (await orderRepo.GetAllWithItemsAsync())
                    .Any(o => o.Status == "Нове" && o.OrderItems.Any(i => i.MenuItemId == id)))
                ModelState.AddModelError("", "Не можна змінити рецепт, поки є нові замовлення з цією позицією.");

            if (!ModelState.IsValid)
            {
                ViewBag.Ingredients = await _ingredientRepo.GetAllAsync();
                ViewBag.Recipe = item.RecipeItems.ToList();
                return View(model);
            }

            item.Title = model.Title;
            item.Description = model.Description;
            item.Category = model.Category;
            item.BasePrice = model.BasePrice;
            item.IsAvailable = model.IsAvailable;

            foreach (var r in item.RecipeItems)
                if (amounts.TryGetValue(r.Id, out var a)) r.RequiredAmount = a;
            if (ingredientId.HasValue)
                item.RecipeItems.Add(new RecipeItem { IngredientId = ingredientId.Value, RequiredAmount = requiredAmount!.Value });

            await _menuRepo.UpdateAsync(item);
            TempData["Success"] = $"Позицію '{item.Title}' оновлено.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id, [FromServices] IOrderRepository orderRepo)
        {
            if ((await orderRepo.GetAllWithItemsAsync()).Any(o => o.OrderItems.Any(i => i.MenuItemId == id)))
                TempData["Error"] = "Не можна видалити позицію, яка є в замовленнях. Зніміть її з продажу.";
            else
            {
                await _menuRepo.DeleteAsync(id);
                TempData["Success"] = "Позицію видалено з меню.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}