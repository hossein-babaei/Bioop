using System.ComponentModel.DataAnnotations;

namespace Bioop.Data
{
    public class ProductSize
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int ProductId { get; set; }
        public virtual Product Product { get; set; }

        [Required]
        public int SizeId { get; set; }
        public virtual Size Size { get; set; }
    }
}
