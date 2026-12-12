using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;
using Xunit;

namespace CoffeePoint.UITests
{
    [CollectionDefinition("WebServerCollection")]
    public class WebServerCollection : ICollectionFixture<ServerFixture> { }

    [Collection("WebServerCollection")]
    public abstract class UiTestBase : IDisposable
    {
        protected readonly IWebDriver Driver;
        protected readonly WebDriverWait Wait;
        protected readonly string BaseUrl;

        protected UiTestBase(ServerFixture server)
        {
            BaseUrl = server.BaseUrl;

            var options = new ChromeOptions();
            options.AddArgument("--ignore-certificate-errors");
            options.AddArgument("--start-maximized");

            Driver = new ChromeDriver(options);
            Wait = new WebDriverWait(Driver, TimeSpan.FromSeconds(10));
        }

        protected IWebElement WaitForVisible(By locator)
        {
            return Wait.Until(driver =>
            {
                var el = driver.FindElement(locator);
                return el.Displayed ? el : null;
            });
        }

        public void Dispose()
        {
            Driver.Quit();
            Driver.Dispose();
        }
    }
}