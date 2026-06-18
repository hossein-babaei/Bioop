using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Bioop.Data
{
    public class SpecialOfferQueue
    {
        [Key]
        [StringLength(50)]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        [Display(Name = "ترتیب نمایش")]
        public short Sort { get; set; }

        [Display(Name = "انقضا (ساعت)")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public short ExpireHour { get; set; } = 24;

        [Display(Name = "وضعیت")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public bool Status { get; set; }

        public DateTime? LastActive { get; set; }

        public bool IsActive { get; set; }

        public virtual ICollection<SpecialOfferQueueDetail> SpecialOfferQueueDetails { get; set; }
    }
}
