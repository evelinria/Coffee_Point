using CoffeePoint.Data;
using CoffeePoint.Models;
using Microsoft.EntityFrameworkCore;

namespace CoffeePoint.Repositories
{
    public class IngredientRepository : IIngredientRepository
    {
        private readonly ApplicationDbContext _context;
        public IngredientRepository(ApplicationDbContext context) => _context = context;

        public async Task<List<Ingredient>> GetAllAsync() =>
            await _context.Ingredients.ToListAsync();

        public async Task<Ingredient?> GetByIdAsync(int id) =>
            await _context.Ingredients.FindAsync(id);

        public async Task AddAsync(Ingredient ingredient)
        {
            _context.Ingredients.Add(ingredient);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Ingredient ingredient)
        {
            _context.Ingredients.Update(ingredient);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var item = await _context.Ingredients.FindAsync(id);
            if (item != null)
            {
                _context.Ingredients.Remove(item);
                await _context.SaveChangesAsync();
            }
        }
    }

    public class MenuRepository : IMenuRepository
    {
        private readonly ApplicationDbContext _context;
        public MenuRepository(ApplicationDbContext context) => _context = context;

        public async Task<List<MenuItem>> GetAllWithRecipesAsync() =>
            await _context.MenuItems
                .Include(m => m.RecipeItems)
                .ThenInclude(r => r.Ingredient)
                .ToListAsync();

        public async Task<MenuItem?> GetByIdWithRecipesAsync(int id) =>
            await _context.MenuItems
                .Include(m => m.RecipeItems)
                .ThenInclude(r => r.Ingredient)
                .FirstOrDefaultAsync(m => m.Id == id);

        public async Task AddAsync(MenuItem item)
        {
            _context.MenuItems.Add(item);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(MenuItem item)
        {
            _context.MenuItems.Update(item);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var item = await _context.MenuItems.FindAsync(id);
            if (item != null)
            {
                _context.MenuItems.Remove(item);
                await _context.SaveChangesAsync();
            }
        }
    }

    public class OrderRepository : IOrderRepository
    {
        private readonly ApplicationDbContext _context;
        public OrderRepository(ApplicationDbContext context) => _context = context;

        public async Task<List<Order>> GetAllWithItemsAsync() =>
            await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.MenuItem)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

        public async Task<Order?> GetByIdWithDetailsAsync(int id) =>
            await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.MenuItem)
                .ThenInclude(m => m!.RecipeItems)
                .ThenInclude(r => r.Ingredient)
                .FirstOrDefaultAsync(o => o.Id == id);

        public async Task AddAsync(Order order)
        {
            _context.Orders.Add(order);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Order order)
        {
            _context.Orders.Update(order);
            await _context.SaveChangesAsync();
        }
    }
}