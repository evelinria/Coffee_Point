using CoffeePoint.Models;
using CoffeePoint.Repositories;

namespace CoffeePoint.Services
{
    public class OrderService
    {
        private readonly IOrderRepository _orderRepo;
        private readonly IMenuRepository _menuRepo;
        private readonly IIngredientRepository _ingredientRepo;

        public OrderService(
            IOrderRepository orderRepo,
            IMenuRepository menuRepo,
            IIngredientRepository ingredientRepo)
        {
            _orderRepo = orderRepo;
            _menuRepo = menuRepo;
            _ingredientRepo = ingredientRepo;
        }

        // ФІЧА 1: Валідація лімітів кількості товарів у замовленні (від 1 до 20 одиниць)
        public void ValidateOrderLimits(Dictionary<int, int> items)
        {
            if (items == null || items.Count == 0)
                throw new ArgumentException("Замовлення не може бути порожнім.");

            if (items.Values.Any(qty => qty <= 0))
                throw new ArgumentException("Кількість кожної позиції має бути більшою за 0.");

            int totalCount = items.Values.Sum();
            if (totalCount > 20)
                throw new InvalidOperationException("Максимальна кількість позицій в одному чеку — 20 одиниць.");
        }

        // ФІЧА 2: Динамічний розрахунок фінальної вартості зі знижкою та промокодом
        public (decimal SubTotal, decimal Discount, decimal FinalTotal) CalculateOrderPrice(decimal subTotal, string? promoCode)
        {
            if (subTotal < 0)
                throw new ArgumentException("Сума замовлення не може бути від'ємною.");

            decimal discountPercent = 0m;

            // Знижка 10% за обсяг від 300 грн включно
            if (subTotal >= 300m)
            {
                discountPercent += 0.10m;
            }

            // Перевірка промокоду
            if (!string.IsNullOrWhiteSpace(promoCode))
            {
                var code = promoCode.Trim().ToUpper();
                if (code == "COFFEE15")
                {
                    discountPercent += 0.15m;
                }
                else if (code == "VIP25")
                {
                    discountPercent += 0.25m;
                }
                else
                {
                    throw new ArgumentException("Недійсний або прострочений промокод.");
                }
            }

            // Максимальна сумарна знижка не перевищує 30%
            if (discountPercent > 0.30m)
            {
                discountPercent = 0.30m;
            }

            decimal discountAmount = Math.Round(subTotal * discountPercent, 2);
            decimal finalTotal = subTotal - discountAmount;

            return (subTotal, discountAmount, finalTotal);
        }

        // ФІЧА 3: Оформлення замовлення з перевіркою залишків та автоматичним списанням інгредієнтів
        public async Task<Order> CreateOrderAsync(Dictionary<int, int> menuItemsWithQuantities, string? promoCode = null)
        {
            ValidateOrderLimits(menuItemsWithQuantities);

            var orderItems = new List<OrderItem>();
            var requiredIngredients = new Dictionary<int, double>();
            var loadedIngredients = new Dictionary<int, Ingredient>();
            decimal subTotal = 0m;

            foreach (var entry in menuItemsWithQuantities)
            {
                var menuItem = await _menuRepo.GetByIdWithRecipesAsync(entry.Key);
                if (menuItem == null)
                    throw new KeyNotFoundException($"Позицію меню з ID {entry.Key} не знайдено.");

                if (!menuItem.IsAvailable)
                    throw new InvalidOperationException($"Позиція '{menuItem.Title}' наразі недоступна.");

                subTotal += menuItem.BasePrice * entry.Value;

                orderItems.Add(new OrderItem
                {
                    MenuItemId = menuItem.Id,
                    Quantity = entry.Value,
                    UnitPrice = menuItem.BasePrice
                });

                // Підрахунок необхідних інгредієнтів за технологічною картою
                foreach (var recipe in menuItem.RecipeItems)
                {
                    double needed = recipe.RequiredAmount * entry.Value;
                    if (requiredIngredients.ContainsKey(recipe.IngredientId))
                        requiredIngredients[recipe.IngredientId] += needed;
                    else
                        requiredIngredients[recipe.IngredientId] = needed;

                    if (!loadedIngredients.ContainsKey(recipe.IngredientId) && recipe.Ingredient != null)
                        loadedIngredients[recipe.IngredientId] = recipe.Ingredient;
                }
            }

            // Перевірка наявності на складі перед списанням
            foreach (var req in requiredIngredients)
            {
                var ingredient = loadedIngredients.ContainsKey(req.Key)
                    ? loadedIngredients[req.Key]
                    : await _ingredientRepo.GetByIdAsync(req.Key);

                if (ingredient == null)
                    throw new KeyNotFoundException($"Інгредієнт ID {req.Key} відсутній у базі.");

                if (ingredient.StockQuantity < req.Value)
                    throw new InvalidOperationException($"Недостатньо ресурсу '{ingredient.Name}'. Потрібно: {req.Value} {ingredient.Unit}, є: {ingredient.StockQuantity} {ingredient.Unit}.");

                loadedIngredients[req.Key] = ingredient;
            }

            // Списання зі складу
            foreach (var req in requiredIngredients)
            {
                var ingredient = loadedIngredients[req.Key];
                ingredient.StockQuantity = Math.Round(ingredient.StockQuantity - req.Value, 2);
                await _ingredientRepo.UpdateAsync(ingredient);
            }

            var priceInfo = CalculateOrderPrice(subTotal, promoCode);

            var order = new Order
            {
                OrderNumber = $"CP-{DateTime.Now:HHmmss}",
                CreatedAt = DateTime.Now,
                Status = "Нове",
                PromoCode = string.IsNullOrWhiteSpace(promoCode) ? null : promoCode.Trim().ToUpper(),
                SubTotal = priceInfo.SubTotal,
                DiscountAmount = priceInfo.Discount,
                TotalPrice = priceInfo.FinalTotal,
                OrderItems = orderItems
            };

            await _orderRepo.AddAsync(order);
            return order;
        }

        // ФІЧА 4: Скасування замовлення з поверненням ресурсів на склад
        public async Task CancelOrderAsync(int orderId)
        {
            var order = await _orderRepo.GetByIdWithDetailsAsync(orderId);
            if (order == null)
                throw new KeyNotFoundException("Замовлення не знайдено.");

            if (order.Status == "Видано")
                throw new InvalidOperationException("Неможливо скасувати вже видане замовлення.");

            if (order.Status == "Скасовано")
                throw new InvalidOperationException("Замовлення вже скасовано.");

            // Повернення інгредієнтів на склад
            foreach (var item in order.OrderItems)
            {
                if (item.MenuItem == null) continue;

                foreach (var recipe in item.MenuItem.RecipeItems)
                {
                    var ingredient = recipe.Ingredient ?? await _ingredientRepo.GetByIdAsync(recipe.IngredientId);
                    if (ingredient != null)
                    {
                        ingredient.StockQuantity = Math.Round(ingredient.StockQuantity + (recipe.RequiredAmount * item.Quantity), 2);
                        await _ingredientRepo.UpdateAsync(ingredient);
                    }
                }
            }

            order.Status = "Скасовано";
            await _orderRepo.UpdateAsync(order);
        }

        // ФІЧА 5: Отримання списку ресурсів із критичним залишком (StockQuantity <= MinThreshold)
        public async Task<List<Ingredient>> GetLowStockAlertsAsync()
        {
            var allIngredients = await _ingredientRepo.GetAllAsync();
            return allIngredients.Where(i => i.StockQuantity <= i.MinThreshold).ToList();
        }
    }
}