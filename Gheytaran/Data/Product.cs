using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gheytaran.Data
{
    public class Product
    {
        [Key]
        [Display(Name = "کد")]
        public int Id { get; set; }

        [Display(Name = "عنوان")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(256, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Title { get; set; }

        [Display(Name = "توضیح کوتاه")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(256, MinimumLength = 6, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Subtitle { get; set; }

        [Display(Name = "معرفی محصول")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public string Introduction { get; set; }

        [StringLength(256)]
        public string Picture { get; set; }

        [Display(Name = "آخرین ویرایش")]
        public DateTime LastUpdate { get; set; } = DateTime.Now;

        [Display(Name = "متا تگ توضیحات سئو")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(256, MinimumLength = 50, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string MetaDesc { get; set; }

        [Display(Name = "متا ایندکس سئو")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public bool IndexMeta { get; set; }

        [Display(Name = "بازدید")]
        public int ViewCount { get; set; } = 0;

        [Display(Name = "برند محصول")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public int BrandId { get; set; }
        public virtual Brand Brand { get; set; }

        [Display(Name = "دسته محصول")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public int CategoryId { get; set; }
        public virtual Category Category { get; set; }

        [Display(Name = "محصول مرتبط")]
        public int? ProductRelatedId { get; set; }
        public virtual ProductRelated ProductRelated { get; set; }

        public virtual ICollection<Comment> Comments { get; set; }
        public virtual ICollection<Wishlist> Wishlists { get; set; }
        public virtual ICollection<ProductAttr> ProductAttrs { get; set; }//handle this on delete
        public virtual ICollection<ProductTag> ProductTags { get; set; }
        public virtual ICollection<ProductVariants> ProductVariants { get; set; }
        public virtual ICollection<ProductGallery> ProductGalleries { get; set; }
    }
}
