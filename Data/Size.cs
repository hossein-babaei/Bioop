using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Bioop.Data
{
    public class Size
    {
        [Key]
        public int Id { get; set; }

        [Display(Name = "ترتیب")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public byte Sort { get; set; }

        [Display(Name = "عنوان")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(128, MinimumLength = 2, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Title { get; set; }

        [Display(Name = "اختصار")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(50, MinimumLength = 1, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Subtitle { get; set; }

        [Display(Name = "طول (سانتی متر)")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(5, MinimumLength = 1, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Width { get; set; }

        [Display(Name = "عرض (سانتی متر)")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(5, MinimumLength = 1, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Height { get; set; }

        [Display(Name = "وضعیت")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public bool Status { get; set; }

        public virtual ICollection<ProductSize> ProductSizes { get; set; }
    }
}
