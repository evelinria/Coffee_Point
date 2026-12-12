using CoffeePoint.Repositories;
using CoffeePoint.Services;
using Microsoft.AspNetCore.Mvc;

namespace CoffeePoint.Controllers
{
    public class OrdersController : Controller
    {
        private readonly IOrderRepository _orderRepo;
        private readonly IMenuRepository _menuRepo;
        private readonly OrderService _orderService;

        public OrdersController(IOrderRepository orderRepo, IMenuRepository menuRepo, OrderService orderService)
        {
            _orderRepo = orderRepo;
            _menuRepo = menuRepo;
            _orderService = orderService;
        }

        public async Task<IActionResult> Index()
        {
            var orders = await _orderRepo.GetAllWithItemsAsync();
            return View(orders);
        }

        public async Task<IActionResult> Create()
        {
            ViewBag.MenuItems = await _menuRepo.GetAllWithRecipesAsync();
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(int menuItemId, int quantity, string? promoCode)
        {
            try
            {
                var items = new Dictionary<int, int> { { menuItemId, quantity } };
                var order = await _orderService.CreateOrderAsync(items, promoCode);
                TempData["Success"] = $"Замовлення {order.OrderNumber} оформлено! До сплати: {order.TotalPrice} грн.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ViewBag.ErrorMessage = ex.Message;
                ViewBag.MenuItems = await _menuRepo.GetAllWithRecipesAsync();
                return View();
            }
        }

        [HttpPost]
        public async Task<IActionResult> Cancel(int id)
        {
            try
            {
                await _orderService.CancelOrderAsync(id);
                TempData["Success"] = "Замовлення скасовано, інгредієнти повернуто на склад.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Complete(int id)
        {
            var order = await _orderRepo.GetByIdWithDetailsAsync(id);
            if (order != null && order.Status != "Скасовано")
            {
                order.Status = "Видано";
                await _orderRepo.UpdateAsync(order);
                TempData["Success"] = $"Замовлення {order.OrderNumber} видано клієнту.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}