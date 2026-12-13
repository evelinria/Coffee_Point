using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using Xunit;

namespace CoffeePoint.UITests
{
    public class ComplexUiTests : UiTestBase
    {
        public ComplexUiTests(ServerFixture server) : base(server) { }

        /// <summary>
        /// Комплексний сценарій 1: Створення нового інгредієнта -> Прив'язка його в рецепті нового напою -> Перевірка відображення рецепту в каталозі меню.
        /// </summary>
        [Fact]
        public void CreateIngredientAndMenuWithRecipe_DisplaysLinkedRecipeInMenu()
        {
            string ingName = $"Сироп_Лаванда_{Guid.NewGuid().ToString("N")[..4]}";
            string drinkName = $"Лавандовий_Раф_{Guid.NewGuid().ToString("N")[..4]}";

            //Створюємо інгредієнт на складі
            Driver.Navigate().GoToUrl($"{BaseUrl}/Ingredients/Create");
            WaitForVisible(By.Id("input-name")).SendKeys(ingName);
            new SelectElement(WaitForVisible(By.Id("input-unit"))).SelectByValue("мл");
            var stockInput = WaitForVisible(By.Id("input-stock"));
            stockInput.Clear();
            stockInput.SendKeys("1000");
            var thresholdInput = WaitForVisible(By.Id("input-threshold"));
            thresholdInput.Clear();
            thresholdInput.SendKeys("100");
            WaitForVisible(By.Id("btn-submit-ingredient")).Click();
            WaitForVisible(By.Id("alert-success"));

            //Створюємо напій із прив'язкою до щойно створеного інгредієнта
            Driver.Navigate().GoToUrl($"{BaseUrl}/Menu/Create");
            WaitForVisible(By.Id("input-title")).SendKeys(drinkName);
            new SelectElement(WaitForVisible(By.Id("input-category"))).SelectByValue("Кавові напої");
            var priceInput = WaitForVisible(By.Id("input-price"));
            priceInput.Clear();
            priceInput.SendKeys("110");

            var ingSelect = new SelectElement(WaitForVisible(By.Id("select-recipe-ingredient")));
            ingSelect.SelectByText($"{ingName} (мл)");

            var amountInput = WaitForVisible(By.Id("input-recipe-amount"));
            amountInput.Clear();
            amountInput.SendKeys("30");

            WaitForVisible(By.Id("btn-submit-menu")).Click();

            //Перевіряємо в таблиці меню наявність напою та його рецептурної норми
            var menuTable = WaitForVisible(By.Id("menu-table"));
            Assert.Contains(drinkName, menuTable.Text);
            Assert.Contains($"{ingName}: 30 мл", menuTable.Text);
        }

        /// <summary>
        /// Комплексний сценарій 2: Створення ресурсу і напою -> Оформлення замовлення з промокодом COFFEE15 -> Перевірка знижки та списання зі складу.
        /// </summary>
        [Fact]
        public void CreateOrderWithPromo_AppliesDiscountAndDeductsStock()
        {
            string ingName = $"Матча_Пудра_{Guid.NewGuid().ToString("N")[..4]}";
            string drinkName = $"Матча_Тонік_{Guid.NewGuid().ToString("N")[..4]}";

            //Додаємо інгредієнт із запасом 500 г
            Driver.Navigate().GoToUrl($"{BaseUrl}/Ingredients/Create");
            WaitForVisible(By.Id("input-name")).SendKeys(ingName);
            var stockInput = WaitForVisible(By.Id("input-stock"));
            stockInput.Clear();
            stockInput.SendKeys("500");
            var thresholdInput = WaitForVisible(By.Id("input-threshold"));
            thresholdInput.Clear();
            thresholdInput.SendKeys("50");
            WaitForVisible(By.Id("btn-submit-ingredient")).Click();
            WaitForVisible(By.Id("alert-success"));

            //Створюємо напій ціною 100 грн з витратою 20 г на порцію
            Driver.Navigate().GoToUrl($"{BaseUrl}/Menu/Create");
            WaitForVisible(By.Id("input-title")).SendKeys(drinkName);
            var priceInput = WaitForVisible(By.Id("input-price"));
            priceInput.Clear();
            priceInput.SendKeys("100");
            new SelectElement(WaitForVisible(By.Id("select-recipe-ingredient"))).SelectByText($"{ingName} (г)");
            var amountInput = WaitForVisible(By.Id("input-recipe-amount"));
            amountInput.Clear();
            amountInput.SendKeys("20");
            WaitForVisible(By.Id("btn-submit-menu")).Click();
            WaitForVisible(By.Id("alert-success"));

            //Оформлюємо замовлення на 2 порції з промокодом COFFEE15
            Driver.Navigate().GoToUrl($"{BaseUrl}/Orders/Create");
            new SelectElement(WaitForVisible(By.Id("select-menu-item"))).SelectByText($"{drinkName} — 100 грн");
            var qtyInput = WaitForVisible(By.Id("input-quantity"));
            qtyInput.Clear();
            qtyInput.SendKeys("2");
            WaitForVisible(By.Id("input-promo")).SendKeys("COFFEE15");
            WaitForVisible(By.Id("btn-submit-order")).Click();

            var successAlert = WaitForVisible(By.Id("alert-success"));
            Assert.Contains("До сплати: 170", successAlert.Text);

            //Переходимо на склад і перевіряємо, що списалося 2 * 20г = 40г 
            Driver.Navigate().GoToUrl($"{BaseUrl}/Ingredients");
            var row = WaitForVisible(By.CssSelector($"tr[data-ingredient-name='{ingName}']"));
            Assert.Contains("460 г", row.FindElement(By.ClassName("ing-stock")).Text);
        }

        /// <summary>
        /// Комплексний сценарій 3: Оформлення замовлення -> Списання інгредієнтів -> Скасування замовлення у журналі -> Повернення ресурсів на склад.
        /// </summary>
        [Fact]
        public void CancelOrder_ChangesStatusAndRestoresIngredientsToStock()
        {
            string ingName = $"Какао_Порошок_{Guid.NewGuid().ToString("N")[..4]}";
            string drinkName = $"Гарячий_Шоколад_{Guid.NewGuid().ToString("N")[..4]}";

            //Створюємо інгредієнт та напій
            Driver.Navigate().GoToUrl($"{BaseUrl}/Ingredients/Create");
            WaitForVisible(By.Id("input-name")).SendKeys(ingName);
            var stockInput = WaitForVisible(By.Id("input-stock"));
            stockInput.Clear();
            stockInput.SendKeys("300");
            var thresholdInput = WaitForVisible(By.Id("input-threshold"));
            thresholdInput.Clear();
            thresholdInput.SendKeys("50");
            WaitForVisible(By.Id("btn-submit-ingredient")).Click();
            WaitForVisible(By.Id("alert-success"));

            Driver.Navigate().GoToUrl($"{BaseUrl}/Menu/Create");
            WaitForVisible(By.Id("input-title")).SendKeys(drinkName);
            var priceInput = WaitForVisible(By.Id("input-price"));
            priceInput.Clear();
            priceInput.SendKeys("90");
            new SelectElement(WaitForVisible(By.Id("select-recipe-ingredient"))).SelectByText($"{ingName} (г)");
            var amountInput = WaitForVisible(By.Id("input-recipe-amount"));
            amountInput.Clear();
            amountInput.SendKeys("50");
            WaitForVisible(By.Id("btn-submit-menu")).Click();
            WaitForVisible(By.Id("alert-success"));

            //Оформлюємо 2 порції
            Driver.Navigate().GoToUrl($"{BaseUrl}/Orders/Create");
            new SelectElement(WaitForVisible(By.Id("select-menu-item"))).SelectByText($"{drinkName} — 90 грн");
            var qtyInput = WaitForVisible(By.Id("input-quantity"));
            qtyInput.Clear();
            qtyInput.SendKeys("2");
            WaitForVisible(By.Id("btn-submit-order")).Click();
            WaitForVisible(By.Id("alert-success"));

            //Натискаємо "Скасувати" на щойно створеному замовленні
            var firstCancelBtn = WaitForVisible(By.CssSelector("#orders-table tbody tr:first-child .btn-cancel-order"));
            firstCancelBtn.Click();

            var cancelAlert = WaitForVisible(By.Id("alert-success"));
            Assert.Contains("повернуто на склад", cancelAlert.Text);

            var statusBadge = WaitForVisible(By.CssSelector("#orders-table tbody tr:first-child .order-status"));
            Assert.Equal("Скасовано", statusBadge.Text.Trim());

            //Перевіряємо на складі, що залишок повернувся до початкових 300 г
            Driver.Navigate().GoToUrl($"{BaseUrl}/Ingredients");
            var row = WaitForVisible(By.CssSelector($"tr[data-ingredient-name='{ingName}']"));
            Assert.Contains("300 г", row.FindElement(By.ClassName("ing-stock")).Text);
        }

        /// <summary>
        /// Комплексний сценарій 4: Вичерпання інгредієнта до критичного порогу -> Перевірка сповіщення на Дашборді -> Поповнення складу -> Зникнення сповіщення.
        /// </summary>
        [Fact]
        public void DepleteStockBelowThreshold_TriggersDashboardAlertAndRestockClearsIt()
        {
            string ingName = $"Вершки_10_{Guid.NewGuid().ToString("N")[..4]}";
            string drinkName = $"Флет_Вайт_{Guid.NewGuid().ToString("N")[..4]}";

            //Створюємо інгредієнт із запасом 200 мл та критичним порогом 100 мл
            Driver.Navigate().GoToUrl($"{BaseUrl}/Ingredients/Create");
            WaitForVisible(By.Id("input-name")).SendKeys(ingName);
            new SelectElement(WaitForVisible(By.Id("input-unit"))).SelectByValue("мл");
            var stockInput = WaitForVisible(By.Id("input-stock"));
            stockInput.Clear();
            stockInput.SendKeys("200");
            var thresholdInput = WaitForVisible(By.Id("input-threshold"));
            thresholdInput.Clear();
            thresholdInput.SendKeys("100");
            WaitForVisible(By.Id("btn-submit-ingredient")).Click();
            WaitForVisible(By.Id("alert-success"));

            //Створюємо напій з витратою 150 мл
            Driver.Navigate().GoToUrl($"{BaseUrl}/Menu/Create");
            WaitForVisible(By.Id("input-title")).SendKeys(drinkName);
            var priceInput = WaitForVisible(By.Id("input-price"));
            priceInput.Clear();
            priceInput.SendKeys("95");
            new SelectElement(WaitForVisible(By.Id("select-recipe-ingredient"))).SelectByText($"{ingName} (мл)");
            var amountInput = WaitForVisible(By.Id("input-recipe-amount"));
            amountInput.Clear();
            amountInput.SendKeys("150");
            WaitForVisible(By.Id("btn-submit-menu")).Click();
            WaitForVisible(By.Id("alert-success"));

            //Оформлюємо 1 порцію напою
            Driver.Navigate().GoToUrl($"{BaseUrl}/Orders/Create");
            new SelectElement(WaitForVisible(By.Id("select-menu-item"))).SelectByText($"{drinkName} — 95 грн");
            WaitForVisible(By.Id("btn-submit-order")).Click();
            WaitForVisible(By.Id("alert-success"));

            //Перевіряємо на Дашборді, що інгредієнт з'явився в таблиці критичних залишків
            Driver.Navigate().GoToUrl(BaseUrl);
            var alertTable = WaitForVisible(By.Id("low-stock-table"));
            Assert.Contains(ingName, alertTable.Text);

            //Поповнюємо склад на +100 мл
            Driver.Navigate().GoToUrl($"{BaseUrl}/Ingredients");
            var row = WaitForVisible(By.CssSelector($"tr[data-ingredient-name='{ingName}']"));
            var restockBtn = row.FindElement(By.TagName("button"));

            ((IJavaScriptExecutor)Driver).ExecuteScript("arguments[0].click();", restockBtn);

            WaitForVisible(By.Id("alert-success"));

            //Перевіряємо на Дашборді, що попередження для цього інгредієнта зникло
            Driver.Navigate().GoToUrl(BaseUrl);
            var updatedPanel = WaitForVisible(By.Id("low-stock-panel"));
            Assert.DoesNotContain(ingName, updatedPanel.Text);
        }
    }
}