using System.ComponentModel.DataAnnotations;

namespace Bioop.Data
{
    public class ProductColor
    {
        [Key]
        public int Id { get; set; }

        [Display(Name = "عنوان")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(128, MinimumLength = 2, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Title { get; set; }

        [Display(Name = "کد رنگ به صورت (#000000)")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(10)]
        public string Hex { get; set; }

        [Required]
        public int ProductId { get; set; }
        public virtual Product Product { get; set; }
    }
}
