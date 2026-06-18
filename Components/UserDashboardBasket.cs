using Bioop.Data;
using Bioop.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;

namespace Bioop.Components
{
    public class UserDashboardBasket : ViewComponent
    {
        private readonly BioopContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public UserDashboardBasket(BioopContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            return View(await _context.Order.SingleOrDefaultAsync(a => a.UserId.Equals(_userManager.GetUserId(UserClaimsPrincipal)) && a.Status.Equals((byte)OrderStatus.Initial) && !a.IsFinally));
        }
    }
}
