using System;
using System.ComponentModel.DataAnnotations;

namespace Bioop.Data
{
    public class SpecialOfferQueueDetail
    {
        [Key]
        [StringLength(50)]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        [Display(Name = "تخفیف (%)")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public int OffPercent { get; set; }

        [Required]
        [StringLength(50)]
        public string SpecialOfferQueueId { get; set; }
        public virtual SpecialOfferQueue SpecialOfferQueue { get; set; }

        [Display(Name = "محصول")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public int ProductId { get; set; }
        public virtual Product Product { get; set; }
    }
}
