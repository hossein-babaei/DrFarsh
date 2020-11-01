using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gheytaran.Data
{
    public class Attr
    {
        [Key]
        [Display(Name = "شناسه")]
        public int Id { get; set; }

        [Display(Name = "عنوان")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(256, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Title { get; set; }

        [Display(Name = "نمایش در جستجو")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public bool Filter { get; set; }

        [Display(Name = "نمایش در توضیحات کالا")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public bool ShowInPage { get; set; }

        [Display(Name = "ترتیب")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public short Sort { get; set; }

        [Required]
        public int CategoryId { get; set; }
        public virtual Category Category { get; set; }

        public virtual ICollection<AttrValue> AttrValues { get; set; }
        public virtual ICollection<ProductAttr> ProductAttrs { get; set; }
    }
}
