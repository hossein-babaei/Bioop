using Bioop.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace Bioop.Components
{
    public class ProductPage : ViewComponent
    {
        private readonly BioopContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ProductPage(BioopContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }
        
        public async Task<IViewComponentResult> InvokeAsync(string section, int? productId, int? relatedId, int? catId, string catName)
        {
            if (section.Equals("wish"))
            {
                string userId = _userManager.GetUserId(UserClaimsPrincipal);
                var wishItem = await _context.Wishlist.AsNoTracking().Where(a => a.UserId.Equals(userId) && a.ProductId.Equals(productId.Value)).SingleOrDefaultAsync();
                if (wishItem != null)
                {
                    ViewData["wishItem"] = true;
                }
                else
                {
                    ViewData["wishItem"] = false;
                }
                ViewData["productId"] = productId.Value;
                return View("WishIcon");
            }
            else
            {
                return View();
            }
        }
    }
}
