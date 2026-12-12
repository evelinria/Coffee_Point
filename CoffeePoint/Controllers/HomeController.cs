using CoffeePoint.Repositories;
using CoffeePoint.Services;
using Microsoft.AspNetCore.Mvc;

namespace CoffeePoint.Controllers
{
    public class HomeController : Controller
    {
        private readonly InventoryService _inventoryService;
        private readonly IOrderRepository _orderRepo;
        private readonly IMenuRepository _menuRepo;

        public HomeController(InventoryService inventoryService, IOrderRepository orderRepo, IMenuRepository menuRepo)
        {
            _inventoryService = inventoryService;
            _orderRepo = orderRepo;
            _menuRepo = menuRepo;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.LowStockAlerts = await _inventoryService.GetLowStockAlertsAsync();
            var orders = await _orderRepo.GetAllWithItemsAsync();
            ViewBag.TotalOrders = orders.Count;
            ViewBag.TotalRevenue = orders.Where(o => o.Status != "Скасовано").Sum(o => o.TotalPrice);
            ViewBag.MenuCount = (await _menuRepo.GetAllWithRecipesAsync()).Count;
            return View();
        }
    }
}