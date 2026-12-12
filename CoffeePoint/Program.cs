using CoffeePoint.Data;
using CoffeePoint.Repositories;
using CoffeePoint.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Підключення бази даних SQLite
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite("Data Source=coffeepoint.db"));

// Реєстрація репозиторіїв та сервісу
builder.Services.AddScoped<IIngredientRepository, IngredientRepository>();
builder.Services.AddScoped<IMenuRepository, MenuRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<InventoryService>();
builder.Services.AddScoped<MenuService>();
builder.Services.AddScoped<OrderService>();

// Add services to the container.
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Автоматичне створення бази даних та таблиць при запуску
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    dbContext.Database.EnsureCreated();

    if (!dbContext.Ingredients.Any())
    {
        var beans = new CoffeePoint.Models.Ingredient { Name = "Зерна Арабіка", Unit = "г", StockQuantity = 1000, MinThreshold = 200 };
        var milk = new CoffeePoint.Models.Ingredient { Name = "Молоко 3.2%", Unit = "мл", StockQuantity = 2000, MinThreshold = 500 };
        var cups = new CoffeePoint.Models.Ingredient { Name = "Стаканчики 250мл", Unit = "шт", StockQuantity = 8, MinThreshold = 10 }; // Одразу критичний залишок для дашборду

        dbContext.Ingredients.AddRange(beans, milk, cups);
        dbContext.SaveChanges();

        var latte = new CoffeePoint.Models.MenuItem
        {
            Title = "Лате Класичний",
            Category = "Кавові напої",
            BasePrice = 85m,
            IsAvailable = true,
            RecipeItems = new List<CoffeePoint.Models.RecipeItem>
            {
                new() { IngredientId = beans.Id, RequiredAmount = 18 },
                new() { IngredientId = milk.Id, RequiredAmount = 200 },
                new() { IngredientId = cups.Id, RequiredAmount = 1 }
            }
        };

        var espresso = new CoffeePoint.Models.MenuItem
        {
            Title = "Еспресо",
            Category = "Кавові напої",
            BasePrice = 55m,
            IsAvailable = true,
            RecipeItems = new List<CoffeePoint.Models.RecipeItem>
            {
                new() { IngredientId = beans.Id, RequiredAmount = 18 },
                new() { IngredientId = cups.Id, RequiredAmount = 1 }
            }
        };

        dbContext.MenuItems.AddRange(latte, espresso);
        dbContext.SaveChanges();
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();