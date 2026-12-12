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
    }
}