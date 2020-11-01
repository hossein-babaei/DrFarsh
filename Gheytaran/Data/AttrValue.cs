using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gheytaran.Data
{
    public class AttrValue
    {
        [Key]
        public int Id { get; set; }

        [Display(Name = "مقدار ویژگی")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(256, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Value { get; set; }

        [Display(Name = "ترتیب")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public int Sort { get; set; }

        [Required]
        public int AttrId { get; set; }
        public virtual Attr Attr { get; set; }

        public virtual ICollection<ProductAttr> ProductAttrs { get; set; }
    }
}
