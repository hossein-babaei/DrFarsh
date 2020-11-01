using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Gheytaran.Data
{
    public class Address
    {
        [Key]
        public int Id { get; set; }

        [Display(Name = "نام و نام خانوادگی گیرنده")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public string ReceiverName { get; set; }

        [Display(Name = "تلفن همراه گیرنده")]
        [RegularExpression(@"09(0[0-9]|1[0-9]|3[1-9]|2[1-9]|9[0-9])-?[0-9]{3}-?[0-9]{4}", ErrorMessage = "شماره همراه وارد شده معتبر نیست.")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(11, MinimumLength = 11, ErrorMessage = "{0} باید {1} رقم باشد.")]
        public string PhoneNumber { get; set; }

        [Display(Name = "آدرس پستی")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public string PostalAddress { get; set; }

        [Display(Name = "کد پستی")]
        [RegularExpression(@"\d{10}", ErrorMessage = "کد پستی وارد شده صحیح نیست.")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(10, MinimumLength = 10, ErrorMessage = "{0} باید {1} رقم باشد.")]
        public string PostalCode { get; set; }

        [Required]
        [StringLength(450)]
        [ForeignKey("ApplicationUser")]
        public string UserId { get; set; }
        public virtual ApplicationUser ApplicationUser { get; set; }

        public int StateId { get; set; }
        public virtual State State { get; set; }

        public int CityId { get; set; }
        public virtual City City { get; set; }
    }
}
