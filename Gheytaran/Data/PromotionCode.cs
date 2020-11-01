using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gheytaran.Data
{
    public class PromotionCode
    {
        [Key]
        public int Id { get; set; }

        [Display(Name = "عنوان")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(128, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Title { get; set; }

        [Display(Name = "کد")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(12, MinimumLength = 4, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Code { get; set; }

        [Display(Name = "تاریخ ثبت")]
        public DateTime CreateDate { get; set; } = DateTime.Now;

        [Display(Name = "تاریخ انقضا")]
        public DateTime ExpireDate { get; set; } = DateTime.Now;

        [Display(Name = "میزان تخفیف")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public double Amount { get; set; }

        [Display(Name = "نوع تخفیف")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public byte Type { get; set; }

        [Display(Name = "حداقل قیمت سبد")]
        public double? CartMinimum { get; set; }

        [Display(Name = "حداکثر قیمت سبد")]
        public double? CartMaximum { get; set; }

        [Display(Name = "در سبد دارای محصول تخفیف دار لحاظ شود؟")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public bool IsActiveForDiscounts { get; set; }

        [Display(Name = "وضعیت")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public bool Status { get; set; }

        public virtual ICollection<Order> Orders { get; set; }
    }
}
