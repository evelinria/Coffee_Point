using CoffeePoint.Data;
using CoffeePoint.Repositories;
using CoffeePoint.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? "Data Source=coffeepoint.db";

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));


builder.Services.AddScoped<IIngredientRepository, IngredientRepository>();
builder.Services.AddScoped<IMenuRepository, MenuRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<InventoryService>();
builder.Services.AddScoped<MenuService>();
builder.Services.AddScoped<OrderService>();


builder.Services.AddControllersWithViews();

var app = builder.Build();

//Автоматичне створення бази даних та таблиць при запуску
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    dbContext.Database.EnsureCreated();

    if (!dbContext.Ingredients.Any())
    {
        CoffeePoint.Models.Ingredient Ing(string name, string unit, double stock, double min) =>
            new() { Name = name, Unit = unit, StockQuantity = stock, MinThreshold = min };

        var beans = Ing("Зерна Арабіка", "г", 1000, 200);
        var milk = Ing("Молоко 3.2%", "мл", 3000, 500);
        var cups = Ing("Стаканчики 250мл", "шт", 150, 20);
        var syrup = Ing("Карамельний сироп", "мл", 80, 100); // критичний залишок для дашборду
        var cocoa = Ing("Какао-порошок", "г", 500, 100);
        var tea = Ing("Зелений чай", "г", 200, 50);
        var cake = Ing("Чізкейк (порції)", "шт", 12, 3);
        var croissant = Ing("Круасани", "шт", 15, 5);

        dbContext.Ingredients.AddRange(beans, milk, cups, syrup, cocoa, tea, cake, croissant);
        dbContext.SaveChanges();

        CoffeePoint.Models.MenuItem Item(string title, string category, decimal price,
            params (CoffeePoint.Models.Ingredient ing, double amount)[] recipe) => new()
            {
                Title = title,
                Category = category,
                BasePrice = price,
                IsAvailable = true,
                RecipeItems = recipe
                .Select(r => new CoffeePoint.Models.RecipeItem { IngredientId = r.ing.Id, RequiredAmount = r.amount })
                .ToList()
            };

        var latte = Item("Лате Класичний", "Кавові напої", 85m, (beans, 18), (milk, 200), (cups, 1));
        var espresso = Item("Еспресо", "Кавові напої", 55m, (beans, 18), (cups, 1));
        var cappuccino = Item("Капучино", "Кавові напої", 80m, (beans, 18), (milk, 150), (cups, 1));
        var raf = Item("Раф Карамельний", "Кавові напої", 110m, (beans, 18), (milk, 100), (syrup, 20), (cups, 1));
        var cacaoDrink = Item("Какао", "Чай та інші напої", 75m, (cocoa, 25), (milk, 200), (cups, 1));
        var greenTea = Item("Чай Зелений", "Чай та інші напої", 50m, (tea, 3), (cups, 1));
        var cheesecake = Item("Чізкейк", "Десерти та випічка", 120m, (cake, 1));
        var croissantItem = Item("Круасан", "Десерти та випічка", 65m, (croissant, 1));

        dbContext.MenuItems.AddRange(latte, espresso, cappuccino, raf, cacaoDrink, greenTea, cheesecake, croissantItem);
        dbContext.SaveChanges();

        CoffeePoint.Models.Order Sale(string number, int hoursAgo, string status, string? promo, decimal discount,
            params (CoffeePoint.Models.MenuItem item, int qty)[] lines)
        {
            var subTotal = lines.Sum(l => l.item.BasePrice * l.qty);
            return new()
            {
                OrderNumber = number,
                CreatedAt = DateTime.Now.AddHours(-hoursAgo),
                Status = status,
                PromoCode = promo,
                SubTotal = subTotal,
                DiscountAmount = discount,
                TotalPrice = subTotal - discount,
                OrderItems = lines
                    .Select(l => new CoffeePoint.Models.OrderItem { MenuItemId = l.item.Id, Quantity = l.qty, UnitPrice = l.item.BasePrice })
                    .ToList()
            };
        }

        dbContext.Orders.AddRange(
            Sale("CP-A1F3C901", 26, "Видано", null, 0m, (latte, 2)),
            Sale("CP-7B2E44D8", 5, "Видано", "COFFEE15", 30m, (cappuccino, 1), (cheesecake, 1)),
            Sale("CP-C90D15AE", 3, "Видано", null, 33m, (raf, 3)),
            Sale("CP-52E8B7F0", 1, "Нове", null, 0m, (espresso, 2)));
        dbContext.SaveChanges();
    }
}

//Configure the HTTP request pipeline.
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