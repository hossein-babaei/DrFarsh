using System;
using System.ComponentModel.DataAnnotations;

namespace Gheytaran.Data
{
    public class OrderDetail
    {
        [Key]
        [StringLength(50)]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        public int Quantity { get; set; }

        public double Price { get; set; }

        public int Discount { get; set; }

        public double DiscountAmount { get; set; }

        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(128, MinimumLength = 2, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Size { get; set; }

        public int VariantId { get; set; }

        [Required]
        [StringLength(50)]
        public string OrderId { get; set; }
        public virtual Order Order { get; set; }

        public int ProductId { get; set; }
        public virtual Product Product { get; set; }
    }
}
