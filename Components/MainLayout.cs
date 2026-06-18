using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;
using Bioop.Data;
using Bioop.Models;
using System;
using Microsoft.AspNetCore.Identity;

namespace Bioop.Components
{
    public class MainLayout : ViewComponent
    {
        private readonly BioopContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public MainLayout(BioopContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IViewComponentResult> InvokeAsync(string section)
        {
            if (section.Equals("PromoBanner"))
            {
                return View(section, await _context.Config.AsNoTracking().Select(a => new PromoBannerVM
                {
                    BtnText = a.PromoBtnText,
                    Date = a.PromoDate.Value,
                    Text = a.PromoText,
                    Url = a.PromoUrl
                }).FirstAsync());
            }
            else if (section.Equals("Basket"))
            {
                if (User.Identity.IsAuthenticated)
                {
                    var order = await _context.Order.SingleOrDefaultAsync(a => a.UserId.Equals(_userManager.GetUserId(UserClaimsPrincipal)) && !a.IsFinally && a.Status == 0);
                    if (order != null)
                    {
                        if (order.Date < DateTime.Now.AddDays(-30))
                        {
                            _context.Remove(order);
                            await _context.SaveChangesAsync();
                            ViewData["Count"] = 0;
                        }
                        else
                        {
                            ViewData["Count"] = order.OrderDetails.Sum(a => a.Count);
                        }
                    }
                    else
                    {
                        ViewData["Count"] = 0;
                    }
                }
                else
                {
                    HttpContext.Request.Cookies.TryGetValue("parsmvcBasket", out string cookie);
                    if (cookie != null)
                    {
                        var order = await _context.Order.SingleOrDefaultAsync(a => a.CookieValue.Equals(cookie) && !a.IsFinally && a.Status == 0);
                        if (order != null)
                        {
                            if (order.Date < DateTime.Now.AddDays(-30))
                            {
                                _context.Remove(order);
                                await _context.SaveChangesAsync();
                                ViewData["Count"] = 0;
                            }
                            else
                            {
                                ViewData["Count"] = order.OrderDetails.Sum(a => a.Count);
                            }
                        }
                        else
                        {
                            ViewData["Count"] = 0;
                        }
                    }
                    else
                    {
                        ViewData["Count"] = 0;
                    }
                }
                return View("BasketNumber");
            }
            else if (section.Equals("MainMenu"))
            {
                return View("MainMenu", await _context.MainMenu.Where(a => a.Status).OrderBy(a => a.Sort).ToListAsync());
            }
            else if (section.Equals("Footer"))
            {
                ViewData["Data"] = await _context.Config.Select(a => a.FooterText).FirstAsync();
                return View("Footer");
            }
            else
            {
                return View();
            }
        }
    }
}
