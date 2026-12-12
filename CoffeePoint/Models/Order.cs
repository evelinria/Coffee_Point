using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CoffeePoint.Models
{
    public class Order
    {
        public int Id { get; set; }

        [Required]
        [StringLength(20)]
        [Display(Name = "Номер замовлення")]
        public string OrderNumber { get; set; } = string.Empty;

        [Display(Name = "Дата та час")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [Required]
        [StringLength(30)]
        [Display(Name = "Статус")]
        public string Status { get; set; } = "Нове";

        [StringLength(30, ErrorMessage = "Промокод занадто довгий")]
        [Display(Name = "Промокод")]
        public string? PromoCode { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Сума без знижки")]
        public decimal SubTotal { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Знижка (грн)")]
        public decimal DiscountAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "До сплати (грн)")]
        public decimal TotalPrice { get; set; }

        public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    }
}