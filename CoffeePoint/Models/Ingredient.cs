using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CoffeePoint.Models
{
    public class Ingredient
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Вкажіть назву інгредієнта")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Назва має містити від 2 до 100 символів")]
        [Display(Name = "Назва ресурсу")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Вкажіть одиницю виміру (г, мл, шт)")]
        [StringLength(20)]
        [Display(Name = "Одиниця виміру")]
        public string Unit { get; set; } = "г";

        [Required(ErrorMessage = "Вкажіть поточний залишок")]
        [Range(0, 1000000, ErrorMessage = "Залишок на складі не може бути від'ємним")]
        [Display(Name = "Залишок на складі")]
        public double StockQuantity { get; set; }

        [Required(ErrorMessage = "Вкажіть мінімальний поріг")]
        [Range(0, 100000, ErrorMessage = "Мінімальний поріг має бути 0 або більше")]
        [Display(Name = "Мінімальний поріг сповіщення")]
        public double MinThreshold { get; set; }

        [NotMapped]
        public bool IsLowStock => StockQuantity <= MinThreshold;

        public ICollection<RecipeItem> RecipeItems { get; set; } = new List<RecipeItem>();
    }
}