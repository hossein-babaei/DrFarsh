using System.ComponentModel.DataAnnotations;

namespace Gheytaran.Data
{
    public class ProductGallery
    {
        [Key]
        public int Id { get; set; }

        [StringLength(50)]
        public string ImageName { get; set; }

        [Required]
        public int ProductId { get; set; }
        public virtual Product Product { get; set; }
    }
}
