using CoffeePoint.Models;
using CoffeePoint.Repositories;
using CoffeePoint.Services;
using Moq;
using Xunit;

namespace CoffeePoint.UnitTests
{
    public class OrderServiceTests
    {
        private readonly Mock<IOrderRepository> _mockOrderRepo;
        private readonly Mock<IMenuRepository> _mockMenuRepo;
        private readonly Mock<IIngredientRepository> _mockIngredientRepo;
        private readonly OrderService _service;

        public OrderServiceTests()
        {
            _mockOrderRepo = new Mock<IOrderRepository>();
            _mockMenuRepo = new Mock<IMenuRepository>();
            _mockIngredientRepo = new Mock<IIngredientRepository>();
            _service = new OrderService(
                _mockOrderRepo.Object,
                _mockMenuRepo.Object,
                _mockIngredientRepo.Object
            );
        }

        //Фіча 1: Валідація лімітів кількості товарів
        /// <summary>
        /// Негативний тест (Фіча 1): Перевіряє відхилення порожнього кошика.
        /// Типи перевірок: Assert.Throws, Assert.Contains.
        /// </summary>
        [Fact]
        public void ValidateOrderLimits_EmptyDictionary_ThrowsArgumentException()
        {
            var items = new Dictionary<int, int>();
            var ex = Assert.Throws<ArgumentException>(() => _service.ValidateOrderLimits(items));
            Assert.Contains("порожнім", ex.Message);
        }

        /// <summary>
        /// Негативний тест (Фіча 1): Перевіряє реакцію на null замість списку товарів.
        /// Типи перевірок: Assert.Throws.
        /// </summary>
        [Fact]
        public void ValidateOrderLimits_NullDictionary_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => _service.ValidateOrderLimits(null!));
        }

        /// <summary>
        /// Негативний тест на нижню межу (Фіча 1): Перевіряє заборону 0 або від'ємної кількості порцій.
        /// Типи перевірок: Assert.Throws.
        /// </summary>
        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public void ValidateOrderLimits_ZeroOrNegativeItemQuantity_ThrowsArgumentException(int invalidQty)
        {
            var items = new Dictionary<int, int> { { 1, invalidQty } };
            Assert.Throws<ArgumentException>(() => _service.ValidateOrderLimits(items));
        }

        /// <summary>
        /// Позитивний тест + тести рівно на межах (Фіча 1): Перевіряє нижню межу (1), середину (10) та верхню межу (20).
        /// Типи перевірок: Assert.Null.
        /// </summary>
        [Theory]
        [InlineData(1)]
        [InlineData(10)]
        [InlineData(20)]
        public void ValidateOrderLimits_ValidTotalQuantity_DoesNotThrow(int totalQty)
        {
            var items = new Dictionary<int, int> { { 1, totalQty } };
            var exception = Record.Exception(() => _service.ValidateOrderLimits(items));
            Assert.Null(exception);
        }

        /// <summary>
        /// Негативний тест на перевищення межі (Фіча 1): Перевіряє відхилення чека при 21 порції.
        /// Типи перевірок: Assert.Throws, Assert.Contains.
        /// </summary>
        [Fact]
        public void ValidateOrderLimits_Boundary21Items_ThrowsInvalidOperationException()
        {
            var items = new Dictionary<int, int> { { 1, 12 }, { 2, 9 } };
            var ex = Assert.Throws<InvalidOperationException>(() => _service.ValidateOrderLimits(items));
            Assert.Contains("20", ex.Message);
        }

        //Фіча 2: Розрахунок фінальної вартості зі знижками та промокодами
        /// <summary>
        /// Негативний тест (Фіча 2): Перевіряє заборону розрахунку вартості для від'ємної суми.
        /// Типи перевірок: Assert.Throws.
        /// </summary>
        [Fact]
        public void CalculateOrderPrice_NegativeSubTotal_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => _service.CalculateOrderPrice(-50m, null));
        }

        /// <summary>
        /// Тест перед межею (Фіча 2): Перевіряє відсутність знижки при сумі 299.99 грн.
        /// Типи перевірок: Assert.Equal, Assert.True.
        /// </summary>
        [Fact]
        public void CalculateOrderPrice_Below300WithoutPromo_NoDiscountApplied()
        {
            var result = _service.CalculateOrderPrice(299.99m, null);
            Assert.Equal(299.99m, result.SubTotal);
            Assert.Equal(0m, result.Discount);
            Assert.True(result.FinalTotal == result.SubTotal);
        }

        /// <summary>
        /// Позитивний тест рівно на межі (Фіча 2): Перевіряє нарахування 10% знижки рівно при 300.00 грн.
        /// Типи перевірок: Assert.Equal, Assert.NotEqual.
        /// </summary>
        [Fact]
        public void CalculateOrderPrice_Exact300WithoutPromo_Applies10PercentDiscount()
        {
            var result = _service.CalculateOrderPrice(300.00m, null);
            Assert.Equal(30.00m, result.Discount);
            Assert.Equal(270.00m, result.FinalTotal);
            Assert.NotEqual(result.SubTotal, result.FinalTotal);
        }

        /// <summary>
        /// Позитивний тест (Фіча 2): Перевіряє застосування промокоду COFFEE15 (15%) незалежно від регістру.
        /// Типи перевірок: Assert.Equal.
        /// </summary>
        [Fact]
        public void CalculateOrderPrice_ValidPromoCoffee15_CaseInsensitive_Applies15Percent()
        {
            var result = _service.CalculateOrderPrice(200.00m, "  coffee15 ");
            Assert.Equal(30.00m, result.Discount);
            Assert.Equal(170.00m, result.FinalTotal);
        }

        /// <summary>
        /// Позитивний тест на верхню межу знижки (Фіча 2): Перевіряє обмеження сумарної знижки стелею у 30%.
        /// Типи перевірок: Assert.Equal.
        /// </summary>
        [Fact]
        public void CalculateOrderPrice_Over300WithVip25_CapsDiscountAt30Percent()
        {
            var result = _service.CalculateOrderPrice(400.00m, "VIP25");
            Assert.Equal(120.00m, result.Discount);
            Assert.Equal(280.00m, result.FinalTotal);
        }

        /// <summary>
        /// Негативний тест (Фіча 2): Перевіряє викидання винятку для недійсного промокоду.
        /// Типи перевірок: Assert.Throws, Assert.Contains.
        /// </summary>
        [Fact]
        public void CalculateOrderPrice_InvalidPromoCode_ThrowsArgumentException()
        {
            var ex = Assert.Throws<ArgumentException>(() => _service.CalculateOrderPrice(150m, "FAKECODE"));
            Assert.Contains("Недійсний", ex.Message);
        }

        //Фіча 3&4: Оформлення, списання інгредієнтів та скасування замовлення
        /// <summary>
        /// Негативний тест (Фіча 3): Перевіряє блокування замовлення при нестачі інгредієнтів на складі.
        /// Типи перевірок: Assert.ThrowsAsync + Moq.Verify(Times.Never).
        /// </summary>
        [Fact]
        public async Task CreateOrderAsync_InsufficientIngredientStock_ThrowsAndDoesNotDeduct()
        {
            var milk = new Ingredient { Id = 10, Name = "Молоко", Unit = "мл", StockQuantity = 350 };
            var latte = new MenuItem
            {
                Id = 1,
                Title = "Лате",
                BasePrice = 80m,
                IsAvailable = true,
                RecipeItems = new List<RecipeItem>
                {
                    new RecipeItem { IngredientId = 10, Ingredient = milk, RequiredAmount = 200 }
                }
            };
            _mockMenuRepo.Setup(r => r.GetByIdWithRecipesAsync(1)).ReturnsAsync(latte);

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _service.CreateOrderAsync(new Dictionary<int, int> { { 1, 2 } }));

            _mockIngredientRepo.Verify(r => r.UpdateAsync(It.IsAny<Ingredient>()), Times.Never);
            _mockOrderRepo.Verify(r => r.AddAsync(It.IsAny<Order>()), Times.Never);
        }

        /// <summary>
        /// Позитивний тест (Фіча 3): Перевіряє повне створення замовлення та списання інгредієнтів.
        /// Типи перевірок: Assert.NotNull, Assert.StartsWith, Assert.Equal + Moq.Verify(Times.Once).
        /// </summary>
        [Fact]
        public async Task CreateOrderAsync_ValidOrder_DeductsIngredientsAndSavesOrder()
        {
            var coffeeBeans = new Ingredient { Id = 1, Name = "Зерна Арабіка", Unit = "г", StockQuantity = 500 };
            var espresso = new MenuItem
            {
                Id = 5,
                Title = "Еспресо",
                BasePrice = 50m,
                IsAvailable = true,
                RecipeItems = new List<RecipeItem>
                {
                    new RecipeItem { IngredientId = 1, Ingredient = coffeeBeans, RequiredAmount = 18 }
                }
            };
            _mockMenuRepo.Setup(r => r.GetByIdWithRecipesAsync(5)).ReturnsAsync(espresso);

            var order = await _service.CreateOrderAsync(new Dictionary<int, int> { { 5, 3 } }, "COFFEE15");

            Assert.NotNull(order);
            Assert.StartsWith("CP-", order.OrderNumber);
            Assert.Equal("Нове", order.Status);
            Assert.Equal(127.50m, order.TotalPrice);
            Assert.Equal(446, coffeeBeans.StockQuantity);

            _mockIngredientRepo.Verify(r => r.UpdateAsync(coffeeBeans), Times.Once);
            _mockOrderRepo.Verify(r => r.AddAsync(It.IsAny<Order>()), Times.Once);
        }

        /// <summary>
        /// Негативний тест (Фіча 4): Перевіряє заборону скасування вже виданого замовлення.
        /// Типи перевірок: Assert.ThrowsAsync, Assert.Contains.
        /// </summary>
        [Fact]
        public async Task CancelOrderAsync_CompletedOrder_ThrowsInvalidOperationException()
        {
            var order = new Order { Id = 1, Status = "Видано" };
            _mockOrderRepo.Setup(r => r.GetByIdWithDetailsAsync(1)).ReturnsAsync(order);

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _service.CancelOrderAsync(1));
            Assert.Contains("видане", ex.Message);
        }

        /// <summary>
        /// Позитивний тест (Фіча 4): Перевіряє скасування замовлення та повернення витрачених інгредієнтів на склад.
        /// Типи перевірок: Assert.Equal + Moq.Verify(Times.Once).
        /// </summary>
        [Fact]
        public async Task CancelOrderAsync_NewOrder_RestoresIngredientsAndUpdatesStatus()
        {
            var syrup = new Ingredient { Id = 3, Name = "Карамельний сироп", Unit = "мл", StockQuantity = 100 };
            var order = new Order
            {
                Id = 10,
                Status = "Нове",
                OrderItems = new List<OrderItem>
                {
                    new OrderItem
                    {
                        Quantity = 2,
                        MenuItem = new MenuItem
                        {
                            RecipeItems = new List<RecipeItem>
                            {
                                new RecipeItem { IngredientId = 3, Ingredient = syrup, RequiredAmount = 25 }
                            }
                        }
                    }
                }
            };
            _mockOrderRepo.Setup(r => r.GetByIdWithDetailsAsync(10)).ReturnsAsync(order);

            await _service.CancelOrderAsync(10);

            Assert.Equal("Скасовано", order.Status);
            Assert.Equal(150, syrup.StockQuantity);
            _mockIngredientRepo.Verify(r => r.UpdateAsync(syrup), Times.Once);
            _mockOrderRepo.Verify(r => r.UpdateAsync(order), Times.Once);
        }

        /// <summary>
        /// Негативний тест (Фіча 3): при недійсному промокоді склад не списується.
        /// Типи перевірок: Assert.ThrowsAsync, Assert.Equal, Verify(Times.Never).
        /// </summary>
        [Fact]
        public async Task CreateOrderAsync_InvalidPromo_DoesNotDeductStock()
        {
            var beans = new Ingredient { Id = 1, StockQuantity = 500 };
            var item = new MenuItem
            {
                Id = 5,
                BasePrice = 50m,
                IsAvailable = true,
                RecipeItems = new List<RecipeItem>
            { new() { IngredientId = 1, Ingredient = beans, RequiredAmount = 18 } }
            };
            _mockMenuRepo.Setup(r => r.GetByIdWithRecipesAsync(5)).ReturnsAsync(item);

            await Assert.ThrowsAsync<ArgumentException>(
                () => _service.CreateOrderAsync(new() { { 5, 1 } }, "FAKE"));

            Assert.Equal(500, beans.StockQuantity);
            _mockIngredientRepo.Verify(r => r.UpdateAsync(It.IsAny<Ingredient>()), Times.Never);
        }
        /// <summary>
        /// Позитивний тест (Фіча 3): два замовлення поспіль отримують різні номери.
        /// Типи перевірок: Assert.NotEqual.
        /// </summary>
        [Fact]
        public async Task CreateOrderAsync_TwoOrdersInARow_HaveDifferentNumbers()
        {
            var item = new MenuItem { Id = 5, BasePrice = 50m, IsAvailable = true };
            _mockMenuRepo.Setup(r => r.GetByIdWithRecipesAsync(5)).ReturnsAsync(item);
            var items = new Dictionary<int, int> { { 5, 1 } };

            var first = await _service.CreateOrderAsync(items);
            var second = await _service.CreateOrderAsync(items);

            Assert.NotEqual(first.OrderNumber, second.OrderNumber);
        }

        /// <summary>
        /// Тест рівно на межі (Фіча 3): залишок дорівнює потрібній кількості.
        /// Типи перевірок: Assert.Equal.
        /// </summary>
        [Fact]
        public async Task CreateOrderAsync_StockExactlyEqualsRequired_DeductsToZero()
        {
            var milk = new Ingredient { Id = 2, StockQuantity = 400 };
            var item = new MenuItem
            {
                Id = 7,
                BasePrice = 80m,
                IsAvailable = true,
                RecipeItems = new List<RecipeItem>
        {
            new RecipeItem { IngredientId = 2, Ingredient = milk, RequiredAmount = 200 }
        }
            };
            _mockMenuRepo.Setup(r => r.GetByIdWithRecipesAsync(7)).ReturnsAsync(item);

            await _service.CreateOrderAsync(new Dictionary<int, int> { { 7, 2 } });

            Assert.Equal(0, milk.StockQuantity);
        }
    }
}