using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Gheytaran.Data
{
    public class ProductAttr
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int ProductId { get; set; }
        public virtual Product Product { get; set; }

        [Required]
        public int AttrId { get; set; }
        public virtual Attr Attr { get; set; }

        [Required]
        [ForeignKey("AttrValue")]
        public int ValueId { get; set; }
        public virtual AttrValue AttrValue { get; set; }
    }
}
