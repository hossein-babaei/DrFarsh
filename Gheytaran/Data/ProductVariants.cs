using System.ComponentModel.DataAnnotations;

namespace Gheytaran.Data
{
    public class ProductVariants
    {
        [Key]
        public int Id { get; set; }

        [Display(Name = "ترتیب")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public short Sort { get; set; }

        [Display(Name = "قیمت")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public double Price { get; set; }

        [Display(Name = "تخفیف (%)")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public int Discount { get; set; }

        [Display(Name = "قیمت با تخفیف")]
        public double DiscountedPrice { get; set; }

        [Display(Name = "موجودی انبار")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public int Stock { get; set; }

        [Display(Name = "تعداد فروش")]
        public int SalesCount { get; set; } = 0;

        [Required]
        public int ProductId { get; set; }
        public virtual Product Product { get; set; }

        [Required]
        [Display(Name = "ابعاد")]
        public int SizeId { get; set; }
        public virtual Size Size { get; set; }
    }
}
