using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Bioop.Data
{
    public class PaymentPortal
    {
        [Key]
        public int Id { get; set; }

        [Display(Name = "نام درگاه")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "طول {0} باید بین {2} الی {1} حرف باشد")]
        public string Title { get; set; }

        [Display(Name = "وضعیت")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [DefaultValue(false)]
        public bool Status { get; set; }

        [StringLength(50)]
        public string Picture { get; set; }

        public virtual ICollection<Order> Orders { get; set; }
    }
}
