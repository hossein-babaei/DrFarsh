using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Gheytaran.Data
{
    public class Comment
    {
        [Key]
        public int Id { get; set; }

        [Display(Name = "عنوان")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(256, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Title { get; set; }

        [Display(Name = "متن نقد و بررسی")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(256, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Text { get; set; }

        [Display(Name = "تاریخ")]
        public DateTime Date { get; set; } = DateTime.Now;

        [Display(Name = "وضعیت تایید")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public bool IsConfirmed { get; set; }

        [Display(Name = "امتیاز")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public byte Rating { get; set; }

        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public int ProductId { get; set; }
        public virtual Product Product { get; set; }

        [ForeignKey("ApplicationUser")]
        [Display(Name = "نویسنده")]
        [StringLength(450)]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public string UserId { get; set; }
        public virtual ApplicationUser ApplicationUser { get; set; }
    }
}
