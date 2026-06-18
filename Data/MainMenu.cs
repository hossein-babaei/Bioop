using System.ComponentModel.DataAnnotations;

namespace Bioop.Data
{
    public class MainMenu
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

        [Display(Name = "پیوند")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public string Href { get; set; }

        [Display(Name = "وضعیت")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public bool Status { get; set; }
    }
}
