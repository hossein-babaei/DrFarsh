using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gheytaran.Data
{
    public class Category
    {
        [Key]
        public int Id { get; set; }

        [Display(Name = "عنوان")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(256, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Name { get; set; }

        [Display(Name = "مسیر یکتا (انگلیسی)")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(256, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Route { get; set; }
        public int ParentId { get; set; }

        [Display(Name = "مرتبه دسته")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public short NodeLevel { get; set; }

        [Display(Name = "وضعیت")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public bool IsActive { get; set; }
        public bool IsLastNode { get; set; }

        [Display(Name = "تصویر")]
        [StringLength(50)]
        public string Picture { get; set; }

        [Display(Name = "ترتیب")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public int Sort { get; set; }

        [Display(Name = "محتوای صفحه")]
        public string PageContent { get; set; }

        [Display(Name = "عنوان متا")]
        [StringLength(256, MinimumLength = 30, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string MetaTitle { get; set; }

        [Display(Name = "توضیحات متا")]
        [StringLength(256, MinimumLength = 50, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string MetaDesc { get; set; }

        public virtual ICollection<Attr> Attrs { get; set; }
        public virtual ICollection<Product> Products { get; set; }
    }
}
