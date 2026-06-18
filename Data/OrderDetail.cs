using System;
using System.ComponentModel.DataAnnotations;

namespace Bioop.Data
{
    public class OrderDetail
    {
        [Key]
        [StringLength(50)]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        public double Price { get; set; }
        public int Discount { get; set; }
        public int Count { get; set; }

        [StringLength(128)]
        public string Size { get; set; }

        [StringLength(128)]
        public string Color { get; set; }

        [Required]
        [StringLength(50)]
        public string OrderId { get; set; }
        public virtual Order Order { get; set; }

        public int ProductId { get; set; }
        public virtual Product Product { get; set; }
    }
}
