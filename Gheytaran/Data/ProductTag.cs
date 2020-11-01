using System.ComponentModel.DataAnnotations;

namespace Gheytaran.Data
{
    public class ProductTag
    {
        [Key]
        public int Id { get; set; }

        public int ProductId { get; set; }
        public virtual Product Product { get; set; }

        public int TagId { get; set; }
        public virtual Tag Tag { get; set; }
    }
}
