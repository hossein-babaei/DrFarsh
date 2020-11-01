using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gheytaran.Data
{
    public class State
    {
        [Key]
        public int Id { get; set; }

        [Display(Name = "نام")]
        [Required(ErrorMessage = "تکمیل کردن {0} ضروری است")]
        [StringLength(50, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Name { get; set; }

        public double Multiplier { get; set; }

        public virtual ICollection<Address> Addresses { get; set; }
        public virtual ICollection<ApplicationUser> ApplicationUsers { get; set; }
    }
}
