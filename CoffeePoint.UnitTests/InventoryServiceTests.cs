using CoffeePoint.Models;
using CoffeePoint.Repositories;
using CoffeePoint.Services;
using Moq;
using Xunit;

namespace CoffeePoint.UnitTests
{
    public class InventoryServiceTests
    {
        private readonly Mock<IIngredientRepository> _mockIngredientRepo;
        private readonly InventoryService _service;

        public InventoryServiceTests()
        {
            _mockIngredientRepo = new Mock<IIngredientRepository>();
            _service = new InventoryService(_mockIngredientRepo.Object);
        }

        /// <summary>
        /// Позитивний тест + межа (Фіча 5): Перевіряє фільтрацію інгредієнтів на межі (500 <= 500) та нижче порогу (15 <= 50).
        /// Типи перевірок: Assert.Equal, Assert.Contains, Assert.DoesNotContain, Assert.False.
        /// </summary>
        [Fact]
        public async Task GetLowStockAlertsAsync_ReturnsOnlyIngredientsAtOrBelowThreshold()
        {
            // Arrange
            var ingredients = new List<Ingredient>
            {
                new Ingredient { Id = 1, Name = "Кава", StockQuantity = 1000, MinThreshold = 300 },
                new Ingredient { Id = 2, Name = "Молоко", StockQuantity = 500, MinThreshold = 500 },
                new Ingredient { Id = 3, Name = "Стаканчики", StockQuantity = 15, MinThreshold = 50 }
            };
            _mockIngredientRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(ingredients);

            // Act
            var alerts = await _service.GetLowStockAlertsAsync();

            // Assert
            Assert.Equal(2, alerts.Count);
            Assert.Contains(alerts, i => i.Name == "Молоко");
            Assert.Contains(alerts, i => i.Name == "Стаканчики");
            Assert.DoesNotContain(alerts, i => i.Name == "Кава");
            Assert.False(ingredients[0].IsLowStock);
        }

        /// <summary>
        /// Негативний / порожній сценарій (Фіча 5): Перевіряє повернення порожнього списку, коли всіх запасів достатньо.
        /// Типи перевірок: Assert.Empty.
        /// </summary>
        [Fact]
        public async Task GetLowStockAlertsAsync_AllStocksSufficient_ReturnsEmptyList()
        {
            // Arrange
            var ingredients = new List<Ingredient>
            {
                new Ingredient { Id = 1, Name = "Цукор", StockQuantity = 2000, MinThreshold = 500 }
            };
            _mockIngredientRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(ingredients);

            // Act
            var alerts = await _service.GetLowStockAlertsAsync();

            // Assert
            Assert.Empty(alerts);
        }

        /// <summary>
        /// Позитивний тест (Склад): Перевіряє коректне поповнення залишку інгредієнта на складі.
        /// Типи перевірок: Assert.Equal + Moq.Verify(Times.Once).
        /// </summary>
        [Fact]
        public async Task RestockIngredientAsync_ValidAmount_IncreasesStock()
        {
            // Arrange
            var milk = new Ingredient { Id = 1, Name = "Молоко", StockQuantity = 200 };
            _mockIngredientRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(milk);

            // Act
            await _service.RestockIngredientAsync(1, 800);

            // Assert
            Assert.Equal(1000, milk.StockQuantity);
            _mockIngredientRepo.Verify(r => r.UpdateAsync(milk), Times.Once);
        }

        /// <summary>
        /// Негативний тест на межу (Склад): Перевіряє заборону поповнення на 0 або від'ємне значення.
        /// Типи перевірок: Assert.ThrowsAsync + Moq.Verify(Times.Never).
        /// </summary>
        [Theory]
        [InlineData(0)]
        [InlineData(-100)]
        public async Task RestockIngredientAsync_ZeroOrNegativeAmount_ThrowsArgumentException(double invalidAmount)
        {
            // Act & Assert
            await Assert.ThrowsAsync<ArgumentException>(() => _service.RestockIngredientAsync(1, invalidAmount));
            _mockIngredientRepo.Verify(r => r.UpdateAsync(It.IsAny<Ingredient>()), Times.Never);
        }

        /// <summary>
        /// Негативний тест (Склад): Перевіряє виняток KeyNotFoundException при спробі поповнити неіснуючий інгредієнт.
        /// Типи перевірок: Assert.ThrowsAsync.
        /// </summary>
        [Fact]
        public async Task RestockIngredientAsync_IngredientNotFound_ThrowsKeyNotFoundException()
        {
            // Arrange
            _mockIngredientRepo.Setup(r => r.GetByIdAsync(999)).ReturnsAsync((Ingredient?)null);

            // Act & Assert
            await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.RestockIngredientAsync(999, 500));
        }
    }
}