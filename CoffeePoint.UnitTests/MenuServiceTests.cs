using CoffeePoint.Models;
using CoffeePoint.Repositories;
using CoffeePoint.Services;
using Moq;
using Xunit;

namespace CoffeePoint.UnitTests
{
    public class MenuServiceTests
    {
        private readonly Mock<IMenuRepository> _mockMenuRepo;
        private readonly Mock<IIngredientRepository> _mockIngredientRepo;
        private readonly MenuService _service;

        public MenuServiceTests()
        {
            _mockMenuRepo = new Mock<IMenuRepository>();
            _mockIngredientRepo = new Mock<IIngredientRepository>();
            _service = new MenuService(_mockMenuRepo.Object, _mockIngredientRepo.Object);
        }

        /// <summary>
        /// Позитивний тест: Перевіряє розрахунок доступних порцій за найменшим залишком інгредієнта у рецепті.
        /// Типи перевірок: Assert.Equal, Assert.InRange.
        /// </summary>
        [Fact]
        public async Task CalculateMaxAvailablePortionsAsync_ValidRecipe_ReturnsLimitingPortionCount()
        {
            //Arrange
            var beans = new Ingredient { Id = 1, StockQuantity = 900 };
            var milk = new Ingredient { Id = 2, StockQuantity = 850 };
            var latte = new MenuItem
            {
                Id = 1,
                IsAvailable = true,
                RecipeItems = new List<RecipeItem>
                {
                    new RecipeItem { IngredientId = 1, Ingredient = beans, RequiredAmount = 18 },
                    new RecipeItem { IngredientId = 2, Ingredient = milk, RequiredAmount = 200 }
                }
            };
            _mockMenuRepo.Setup(r => r.GetByIdWithRecipesAsync(1)).ReturnsAsync(latte);

            //Act
            int portions = await _service.CalculateMaxAvailablePortionsAsync(1);

            //Assert
            Assert.Equal(4, portions);
            Assert.InRange(portions, 1, 10);
        }

        /// <summary>
        /// Негативний тест: Перевіряє, що для вимкненої з продажу позиції повертається 0 доступних порцій.
        /// Типи перевірок: Assert.Equal.
        /// </summary>
        [Fact]
        public async Task CalculateMaxAvailablePortionsAsync_UnavailableItem_ReturnsZero()
        {
            //Arrange
            var item = new MenuItem { Id = 2, IsAvailable = false };
            _mockMenuRepo.Setup(r => r.GetByIdWithRecipesAsync(2)).ReturnsAsync(item);

            //Act
            int portions = await _service.CalculateMaxAvailablePortionsAsync(2);

            //Assert
            Assert.Equal(0, portions);
        }

        /// <summary>
        /// Негативний тест: Перевіряє викидання KeyNotFoundException для неіснуючої позиції меню.
        /// Типи перевірок: Assert.ThrowsAsync.
        /// </summary>
        [Fact]
        public async Task CalculateMaxAvailablePortionsAsync_ItemNotFound_ThrowsKeyNotFoundException()
        {
            //Arrange
            _mockMenuRepo.Setup(r => r.GetByIdWithRecipesAsync(404)).ReturnsAsync((MenuItem?)null);

            //Act & Assert
            await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.CalculateMaxAvailablePortionsAsync(404));
        }

        /// <summary>
        /// Тест на межі: залишку 0.3 при витраті 0.1 має вистачати рівно на 3 порції.
        /// Типи перевірок: Assert.Equal.
        /// </summary>
        [Fact]
        public async Task CalculateMaxAvailablePortionsAsync_FractionalAmounts_ReturnsExactCount()
        {
            // Arrange
            var syrup = new Ingredient { Id = 1, StockQuantity = 0.3 };
            var item = new MenuItem
            {
                Id = 1,
                IsAvailable = true,
                RecipeItems = new List<RecipeItem>
        {
            new() { IngredientId = 1, Ingredient = syrup, RequiredAmount = 0.1 }
        }
            };
            _mockMenuRepo.Setup(r => r.GetByIdWithRecipesAsync(1)).ReturnsAsync(item);

            // Act
            int portions = await _service.CalculateMaxAvailablePortionsAsync(1);

            // Assert
            Assert.Equal(3, portions);
        }
    }
}