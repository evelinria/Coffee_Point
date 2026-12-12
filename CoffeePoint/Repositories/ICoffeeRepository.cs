using CoffeePoint.Models;

namespace CoffeePoint.Repositories
{
    public interface IIngredientRepository
    {
        Task<List<Ingredient>> GetAllAsync();
        Task<Ingredient?> GetByIdAsync(int id);
        Task AddAsync(Ingredient ingredient);
        Task UpdateAsync(Ingredient ingredient);
        Task DeleteAsync(int id);
    }

    public interface IMenuRepository
    {
        Task<List<MenuItem>> GetAllWithRecipesAsync();
        Task<MenuItem?> GetByIdWithRecipesAsync(int id);
        Task AddAsync(MenuItem item);
        Task UpdateAsync(MenuItem item);
        Task DeleteAsync(int id);
    }

    public interface IOrderRepository
    {
        Task<List<Order>> GetAllWithItemsAsync();
        Task<Order?> GetByIdWithDetailsAsync(int id);
        Task AddAsync(Order order);
        Task UpdateAsync(Order order);
    }
}