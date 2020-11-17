using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gheytaran.Data
{
    public class Blog
    {
        [Key]
        public int Id { get; set; }

        [Display(Name = "عنوان")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(256, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Title { get; set; }

        [Display(Name = "شرح")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(512, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Description { get; set; }

        [Display(Name = "تاریخ")]
        public DateTime Date { get; set; } = DateTime.Now;

        [Display(Name = "محتوا")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public string Text { get; set; }

        [Display(Name = "تصویر")]
        [StringLength(50)]
        public string Image { get; set; }

        [Display(Name = "بازدید")]
        public int ViewCount { get; set; } = 0;

        [Display(Name = "عنوان متا")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(256, MinimumLength = 30, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string MetaTitle { get; set; }

        [Display(Name = "توضیحات متا")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(256, MinimumLength = 50, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string MetaDesc { get; set; }

        [Display(Name = "نویسنده")]
        [StringLength(450)]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public string ApplicationUserId { get; set; }
        public virtual ApplicationUser ApplicationUser { get; set; }

        public virtual ICollection<BlogTag> BlogTags { get; set; }
    }
}
