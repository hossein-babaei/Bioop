using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Bioop.Data
{
    public class Product
    {
        [Key]
        [Display(Name = "کد")]
        public int Id { get; set; }

        [Display(Name = "عنوان")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(256, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Title { get; set; }

        [Display(Name = "توضیح کوتاه")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(256, MinimumLength = 6, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Subtitle { get; set; }

        [Display(Name = "معرفی محصول")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public string Introduction { get; set; }

        [Display(Name = "قیمت (تومان)")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public double Price { get; set; } = 0;

        [Display(Name = "محدودیت سبد (عدد)")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public int BasketLimit { get; set; } = 0;

        [Display(Name = "میزان تخفیف (%)")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public int Discount { get; set; } = 0;

        [Display(Name = "وزن (گرم)")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public double Weight { get; set; } = 0;

        [StringLength(50)]
        public string Picture { get; set; }

        [StringLength(50)]
        public string TagPicture { get; set; }

        [Display(Name = "آخرین ویرایش")]
        public DateTime LastUpdate { get; set; } = DateTime.Now;

        [Display(Name = "متا تگ توضیحات سئو")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(256, MinimumLength = 50, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string MetaDesc { get; set; }

        [Display(Name = "بازدید")]
        public int ViewCount { get; set; } = 0;
        public int SalesCount { get; set; } = 0;

        public bool Status { get; set; }
        public bool AvailabilityStatus { get; set; }

        public virtual ICollection<Wishlist> Wishlists { get; set; }
        public virtual ICollection<ProductTag> ProductTags { get; set; }
        public virtual ICollection<OrderDetail> OrderDetails { get; set; }
        public virtual ICollection<ProductSize> ProductSizes { get; set; }
        public virtual ICollection<ProductColor> ProductColors { get; set; }
        public virtual ICollection<ProductGallery> ProductGalleries { get; set; }
        public virtual ICollection<SpecialOfferQueueDetail> SpecialOfferQueueDetails { get; set; }
    }
}
