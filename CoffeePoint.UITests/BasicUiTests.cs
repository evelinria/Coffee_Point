using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using Xunit;

namespace CoffeePoint.UITests
{
    public class BasicUiTests : UiTestBase
    {
        public BasicUiTests(ServerFixture server) : base(server) { }

        /// <summary>
        /// Базовий UI-тест 1: Перевірка відкриття Дашборду, відображення карток статистики та блоку критичних залишків.
        /// </summary>
        [Fact]
        public void Dashboard_LoadsAndDisplaysStatisticsAndAlerts()
        {
            Driver.Navigate().GoToUrl(BaseUrl);

            var title = WaitForVisible(By.Id("page-title"));
            var menuCount = WaitForVisible(By.Id("stat-menu-count"));
            var ordersCount = WaitForVisible(By.Id("stat-orders-count"));
            var lowStockPanel = WaitForVisible(By.Id("low-stock-panel"));

            Assert.Contains("CoffeePoint", title.Text);
            Assert.True(int.Parse(menuCount.Text) >= 2);
            Assert.True(int.Parse(ordersCount.Text) >= 0);
            Assert.True(lowStockPanel.Displayed);
        }

        /// <summary>
        /// Базовий UI-тест 2: Навігація між усіма головними розділами сайту через верхнє меню.
        /// </summary>
        [Fact]
        public void Navigation_SwitchesBetweenAllMainPages()
        {
            Driver.Navigate().GoToUrl(BaseUrl);

            WaitForVisible(By.Id("nav-menu")).Click();
            Assert.Equal("Меню кав'ярні", WaitForVisible(By.Id("page-title")).Text);

            WaitForVisible(By.Id("nav-ingredients")).Click();
            Assert.Equal("Склад інгредієнтів", WaitForVisible(By.Id("page-title")).Text);

            WaitForVisible(By.Id("nav-orders")).Click();
            Assert.Equal("Журнал замовлень", WaitForVisible(By.Id("page-title")).Text);

            WaitForVisible(By.Id("nav-new-order")).Click();
            Assert.Equal("Нове замовлення", WaitForVisible(By.Id("page-title")).Text);
        }

        /// <summary>
        /// Базовий UI-тест 3: Додавання нового інгредієнта на склад та перевірка його появи у таблиці.
        /// </summary>
        [Fact]
        public void Ingredients_CreateValidIngredient_AppearsInTable()
        {
            string uniqueName = $"Кориця_{Guid.NewGuid().ToString("N")[..5]}";
            Driver.Navigate().GoToUrl($"{BaseUrl}/Ingredients/Create");

            WaitForVisible(By.Id("input-name")).SendKeys(uniqueName);
            new SelectElement(WaitForVisible(By.Id("input-unit"))).SelectByValue("г");

            var stockInput = WaitForVisible(By.Id("input-stock"));
            stockInput.Clear();
            stockInput.SendKeys("450");

            var thresholdInput = WaitForVisible(By.Id("input-threshold"));
            thresholdInput.Clear();
            thresholdInput.SendKeys("100");

            WaitForVisible(By.Id("btn-submit-ingredient")).Click();

            var alert = WaitForVisible(By.Id("alert-success"));
            var table = WaitForVisible(By.Id("ingredients-table"));

            Assert.Contains(uniqueName, alert.Text);
            Assert.Contains(uniqueName, table.Text);
        }

        /// <summary>
        /// Базовий UI-тест 4: Негативна перевірка валідації форми інгредієнта (від'ємний залишок блокує збереження).
        /// </summary>
        [Fact]
        public void Ingredients_NegativeStock_ShowsValidationError()
        {
            Driver.Navigate().GoToUrl($"{BaseUrl}/Ingredients/Create");

            WaitForVisible(By.Id("input-name")).SendKeys("Тестовий продукт");
            var stockInput = WaitForVisible(By.Id("input-stock"));
            stockInput.Clear();
            stockInput.SendKeys("-25");

            WaitForVisible(By.Id("btn-submit-ingredient")).Click();

            var validationSummary = WaitForVisible(By.Id("validation-errors"));
            Assert.Contains("від'ємним", validationSummary.Text);
        }

        /// <summary>
        /// Базовий UI-тест 5: Додавання нової позиції меню та перевірка фільтрації за категоріями.
        /// </summary>
        [Fact]
        public void Menu_CreateDessertAndFilterByCategory_ShowsOnlyFilteredItems()
        {
            string uniqueDessert = $"Чізкейк_{Guid.NewGuid().ToString("N")[..5]}";
            Driver.Navigate().GoToUrl($"{BaseUrl}/Menu/Create");

            WaitForVisible(By.Id("input-title")).SendKeys(uniqueDessert);
            new SelectElement(WaitForVisible(By.Id("input-category"))).SelectByValue("Десерти та випічка");

            var priceInput = WaitForVisible(By.Id("input-price"));
            priceInput.Clear();
            priceInput.SendKeys("125");

            WaitForVisible(By.Id("btn-submit-menu")).Click();

            WaitForVisible(By.Id("filter-desserts")).Click();
            var menuTable = WaitForVisible(By.Id("menu-table"));

            Assert.Contains(uniqueDessert, menuTable.Text);
            Assert.DoesNotContain("Еспресо", menuTable.Text);
        }

        /// <summary>
        /// Базовий UI-тест 6: Негативний сценарій оформлення замовлення з недійсним промокодом.
        /// </summary>
        [Fact]
        public void Orders_InvalidPromoCode_DisplaysBusinessError()
        {
            //Створюємо власну позицію без прив'язки до складу, щоб тест не залежав від залишків
            string uniqueItem = $"Круасан_{Guid.NewGuid().ToString("N")[..5]}";
            Driver.Navigate().GoToUrl($"{BaseUrl}/Menu/Create");
            WaitForVisible(By.Id("input-title")).SendKeys(uniqueItem);
            var priceInput = WaitForVisible(By.Id("input-price"));
            priceInput.Clear();
            priceInput.SendKeys("65");
            WaitForVisible(By.Id("btn-submit-menu")).Click();
            WaitForVisible(By.Id("alert-success"));

            //Оформлюємо замовлення на цю позицію з недійсним промокодом
            Driver.Navigate().GoToUrl($"{BaseUrl}/Orders/Create");
            new SelectElement(WaitForVisible(By.Id("select-menu-item"))).SelectByText($"{uniqueItem} — 65 грн");

            var qtyInput = WaitForVisible(By.Id("input-quantity"));
            qtyInput.Clear();
            qtyInput.SendKeys("2");

            WaitForVisible(By.Id("input-promo")).SendKeys("WRONG_PROMO_999");
            WaitForVisible(By.Id("btn-submit-order")).Click();

            var errorAlert = WaitForVisible(By.Id("order-error-alert"));
            Assert.Contains("Недійсний", errorAlert.Text);
        }
        /// <summary>
        /// Базовий UI-тест 7: Негативна перевірка форми меню (нульова витрата інгредієнта має показати помилку).
        /// </summary>
        [Fact]
        public void Menu_ZeroRecipeAmount_ShowsValidationError()
        {
            Driver.Navigate().GoToUrl($"{BaseUrl}/Menu/Create");
            WaitForVisible(By.Id("input-title")).SendKeys($"Капучино_{Guid.NewGuid().ToString("N")[..5]}");
            var price = WaitForVisible(By.Id("input-price"));
            price.Clear();
            price.SendKeys("70");
            new SelectElement(WaitForVisible(By.Id("select-recipe-ingredient"))).SelectByText("Молоко 3.2% (мл)");
            WaitForVisible(By.Id("input-recipe-amount")).SendKeys("0");

            WaitForVisible(By.Id("btn-submit-menu")).Click();

            var errors = WaitForVisible(By.Id("validation-errors"));
            Assert.Contains("більшою за 0", errors.Text);
        }
    }
}