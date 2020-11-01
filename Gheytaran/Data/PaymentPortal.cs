using System.ComponentModel.DataAnnotations;

namespace Gheytaran.Data
{
    public class PaymentPortal
    {
        [Key]
        [Display(Name = "شناسه")]
        public int Id { get; set; }

        [Display(Name = "نام درگاه")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "طول {0} باید بین {2} الی {1} حرف باشد")]
        public string Title { get; set; }

        [Display(Name = "وضعیت")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public bool Status { get; set; }

        [StringLength(50)]
        public string Picture { get; set; }
    }
}
