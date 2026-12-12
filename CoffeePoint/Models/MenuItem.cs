using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CoffeePoint.Models
{
    public class MenuItem
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Вкажіть назву позиції меню")]
        [StringLength(120, MinimumLength = 2, ErrorMessage = "Назва має містити від 2 до 120 символів")]
        [Display(Name = "Назва позиції")]
        public string Title { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "Опис не може перевищувати 500 символів")]
        [Display(Name = "Опис")]
        public string? Description { get; set; }

        [Required(ErrorMessage = "Оберіть категорію")]
        [StringLength(50)]
        [Display(Name = "Категорія")]
        public string Category { get; set; } = "Кавові напої";

        [Required(ErrorMessage = "Вкажіть ціну")]
        [Range(1.0, 10000.0, ErrorMessage = "Ціна повинна бути в межах від 1 до 10 000 грн")]
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Ціна (грн)")]
        public decimal BasePrice { get; set; }

        [Display(Name = "Доступно до замовлення")]
        public bool IsAvailable { get; set; } = true;

        public ICollection<RecipeItem> RecipeItems { get; set; } = new List<RecipeItem>();
        public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    }
}