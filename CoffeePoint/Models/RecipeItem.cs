using System.ComponentModel.DataAnnotations;

namespace CoffeePoint.Models
{
    public class RecipeItem
    {
        public int Id { get; set; }

        [Required]
        public int MenuItemId { get; set; }
        public MenuItem? MenuItem { get; set; }

        [Required(ErrorMessage = "Оберіть інгредієнт")]
        [Display(Name = "Інгредієнт")]
        public int IngredientId { get; set; }
        public Ingredient? Ingredient { get; set; }

        [Required(ErrorMessage = "Вкажіть норму витрати")]
        [Range(0.1, 10000, ErrorMessage = "Витрата на порцію має бути більшою за 0")]
        [Display(Name = "Кількість на 1 порцію")]
        public double RequiredAmount { get; set; }
    }
}