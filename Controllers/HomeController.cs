using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Bioop.Models;
using Bioop.Data;
using Microsoft.EntityFrameworkCore;
using Helpers;
using Microsoft.Extensions.Caching.Memory;
using MD.PersianDateTime.Standard;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Authorization;
using reCAPTCHA.AspNetCore.Attributes;
using X.PagedList;

namespace Bioop.Controllers
{
    public class HomeController : Controller
    {
        private readonly BioopContext db;
        private readonly ILinkTools _linkTools;
        private readonly IMemoryCache _memoryCache;
        private readonly UserManager<ApplicationUser> _userManager;

        public HomeController(
            BioopContext bioopContext,
            ILinkTools linkTools,
            IMemoryCache memoryCache,
            UserManager<ApplicationUser> userManager)
        {
            db = bioopContext;
            _linkTools = linkTools;
            _memoryCache = memoryCache;
            _userManager = userManager;
        }

        [Route("developer-info")]
        public IActionResult DeveloperInfo()
        {
            var settings = new Newtonsoft.Json.JsonSerializerSettings
            {
                Formatting = Newtonsoft.Json.Formatting.Indented
            };
            return Json(new Dictionary<string, string>
            {
                ["Developed By"] = "Ho3ein Babaei",
                ["Phone Number"] = "+989108897900",
                ["Company"] = "https://parsmvc.ir",
                ["Email"] = "info@parsmvc.ir",
                ["Gmail"] = "hossein.babaei.dev@gmail.com",
                ["Specialty"] = "Expert in Microsoft .NET Framework (ASP.NET MVC & ASP.NET Core MVC) and front end goodies"
            }, settings);
        }

        public async Task<IActionResult> Index()
        {
            var config = await db.Config.AsNoTracking().Select(a => new { a.HomeTitle, a.HomeMetaDesc }).FirstAsync();

            var model = new HomepageVM
            {
                Title = config.HomeTitle,
                MetaDescription = config.HomeMetaDesc,
                MainSlider = await db.MainSlider.AsNoTracking().Where(a => a.Date.AddDays(a.Expire.Value) > DateTime.Now).OrderBy(a => a.Sort).ToListAsync(),
                Products = await db.Product.AsNoTracking().Where(a => a.Status && !string.IsNullOrEmpty(a.Picture) && a.ProductColors.Any() && a.ProductSizes.Any()).Select(a => new ProductListDetailVM
                {
                    AvailabilityStatus = a.AvailabilityStatus,
                    Discount = a.Discount,
                    Id = a.Id,
                    Picture = a.Picture,
                    Price = a.Price,
                    Subtitle = a.Subtitle,
                    Title = a.Title,
                    UpdateDate = a.LastUpdate,
                    IsSpecial = false
                }).OrderByDescending(a => a.UpdateDate).Take(12).ToListAsync()
            };

            foreach (var item in model.Products)
            {
                var specialOffer = await GetSpecialOfferDiscount(item.Id);

                if (specialOffer > 0)
                {
                    item.Discount = specialOffer;
                    item.IsSpecial = true;
                }
            }

            //var x = db.SpecialOfferQueue.Where(a => a.Status);

            //if (await x.AnyAsync(a => a.IsActive))
            //{
            //    model.SpecialOffer = await x.SingleAsync(a => a.IsActive);

            //    if (model.SpecialOffer.LastActive.Value.AddHours(model.SpecialOffer.ExpireHour) < DateTime.Now)
            //    {
            //        model.SpecialOffer.IsActive = false;
            //        db.Update(model.SpecialOffer);

            //        //checking carts
            //        foreach (var item in model.SpecialOffer.SpecialOfferQueueDetails)
            //        {
            //            var cartItem = await (from a in db.Order
            //                                  join b in db.OrderDetail on a.Id equals b.OrderId
            //                                  where !a.IsFinally && a.Status.Equals((byte)OrderStatus.Initial) && b.ProductId.Equals(item.ProductId)
            //                                  select b).SingleOrDefaultAsync();
            //            if (cartItem != null)
            //            {
            //                cartItem.Discount = cartItem.Product.Discount;
            //                db.Update(cartItem);
            //            }
            //        }

            //        var xx = await x.OrderBy(a => a.Sort).FirstOrDefaultAsync(a => a.Sort > model.SpecialOffer.Sort);
            //        if (xx == null)
            //        {
            //            xx = await x.OrderBy(a => a.Sort).FirstAsync();
            //        }

            //        xx.IsActive = true;
            //        xx.LastActive = DateTime.Now.Date;

            //        db.Update(xx);
            //        await db.SaveChangesAsync();

            //        model.SpecialOffer = xx;
            //    }
            //}
            //else
            //{
            //    model.SpecialOffer = await x.OrderBy(a => a.Sort).FirstOrDefaultAsync();
            //    model.SpecialOffer.IsActive = true;
            //    model.SpecialOffer.LastActive = DateTime.Now.Date;
            //    db.Update(model.SpecialOffer);
            //    await db.SaveChangesAsync();
            //}

            return View(model);
        }

        [HttpGet]
        [Route("contact")]
        public async Task<ViewResult> Contact()
        {
            var config = await db.Config.AsNoTracking().Select(a => new { a.ContactMetaDesc, a.ContactTitle, a.Tel, a.Email }).FirstAsync();
            ViewData["Config"] = new ContactUsVM
            {
                Email = config.Email,
                MetaDesc = config.ContactMetaDesc,
                Phone = config.Tel,
                Title = config.ContactTitle
            };
            return View();
        }

        [HttpPost]
        [ValidateRecaptcha]
        public async Task<IActionResult> Contact(ContactUs c)
        {
            if (ModelState.IsValid)
            {
                db.Add(c);
                try
                {
                    await db.SaveChangesAsync();
                    TempData["msg"] = "پیغام شما برای کارشناسان ما ارسال شد. پس از بررسی در صورت لزوم با شما تماس گرفته می شود. |danger";
                }
                catch (Exception)
                {
                    TempData["msg"] = "عملیات با خطا مواجه شد. خطا در برقراری ارتباط با سرور. |danger";
                }
            }
            else
            {
                TempData["msg"] = "درخواست شما غیر مجاز است. لطفا فرم را بررسی نمائید. |danger";
            }
            return RedirectToAction("Contact");
        }

        [Route("catalog/{key}")]
        public async Task<IActionResult> TagPage(string key, int? p)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return BadRequest();
            }

            bool isTag = false;
            var data = db.Product.AsNoTracking().Where(a => a.Status && !string.IsNullOrEmpty(a.Picture) && a.ProductColors.Any() && a.ProductSizes.Any());

            if (key.Equals("products"))
            {
                data.OrderByDescending(a => a.LastUpdate);
                ViewBag.name = "محصولات";
            }
            else if (key.Equals("latest-product"))
            {
                data = data.OrderByDescending(a => a.LastUpdate);
                ViewBag.name = "محصولات جدید";
            }
            else if (key.Equals("popular"))
            {
                data = data.OrderByDescending(a => a.ViewCount);
                ViewBag.name = "محصولات محبوب";
            }
            else if (key.Equals("most-sales"))
            {
                data = data.OrderByDescending(a => a.SalesCount);
                ViewBag.name = "محصولات پرفروش";
            }
            else
            {
                isTag = true;

                var tag = await db.Tag.AsNoTracking().SingleOrDefaultAsync(a => a.Type.Equals((byte)TagType.Product) && a.UniqueName.Equals(key));
                if (tag != null)
                {
                    var productIds = await db.ProductTag.Where(a => a.TagId.Equals(tag.Id)).Select(a => a.ProductId).ToListAsync();
                    data = data.Where(a => productIds.Contains(a.Id)).OrderByDescending(a => a.Id);
                    ViewBag.name = tag.Name;
                    ViewData["TagDetail"] = tag;
                }
                else
                    return NotFound();
            }

            IQueryable<ProductListDetailVM> finalData;

            if (isTag)
            {
                finalData = data.Select(a => new ProductListDetailVM
                {
                    Id = a.Id,
                    Picture = a.TagPicture,
                    Title = a.Title,
                    Subtitle = a.Subtitle,
                    Discount = a.Discount,
                    Price = a.Price,
                    IsSpecial = false,
                    UpdateDate = a.LastUpdate,
                    AvailabilityStatus = a.AvailabilityStatus
                });
            }
            else
            {
                finalData = data.Select(a => new ProductListDetailVM
                {
                    Id = a.Id,
                    Picture = a.Picture,
                    Title = a.Title,
                    Subtitle = a.Subtitle,
                    Discount = a.Discount,
                    Price = a.Price,
                    IsSpecial = false,
                    UpdateDate = a.LastUpdate,
                    AvailabilityStatus = a.AvailabilityStatus
                });
            }

            int pageSize;

            if (isTag)
                pageSize = 10;
            else
                pageSize = 12;

            var pageNum = p ?? 1;
            var onePageOfData = await finalData.ToPagedListAsync(pageNum, pageSize);

            foreach (var item in onePageOfData)
            {
                var specialOffer = await GetSpecialOfferDiscount(item.Id);

                if (specialOffer > 0)
                {
                    item.Discount = specialOffer;
                    item.IsSpecial = true;
                }
            }

            ViewBag.data = onePageOfData;
            ViewBag.key = key;

            if (isTag)
                return View();
            else
            {
                ViewData["Tags"] = await db.Tag.AsNoTracking().Where(a => a.Type.Equals((byte)TagType.Product)).OrderBy(a => a.Name).ToListAsync();
                return View("ProductList");
            }
        }

        [HttpPost]
        public async Task<PartialViewResult> FilterProduct(string sort, string keyword, int? p)
        {
            var data = db.Product.AsNoTracking().Where(a => a.Status && !string.IsNullOrEmpty(a.Picture) && a.ProductColors.Any() && a.ProductSizes.Any());

            switch (sort)
            {
                case "recent":
                    data = data.OrderByDescending(a => a.LastUpdate);
                    break;
                case "popular":
                    data = data.OrderByDescending(a => a.ViewCount);
                    break;
                case "sales":
                    data = data.OrderByDescending(a => a.SalesCount);
                    break;
                default:
                    break;
            }

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                data = data.Where(a => a.Title.Contains(keyword));
            }

            var finalData = data.Select(a => new ProductListDetailVM
            {
                Id = a.Id,
                Picture = a.Picture,
                Title = a.Title,
                Subtitle = a.Subtitle,
                Discount = a.Discount,
                Price = a.Price,
                IsSpecial = false,
                UpdateDate = a.LastUpdate,
                AvailabilityStatus = a.AvailabilityStatus
            });

            var pageNum = p ?? 1;
            var onePageOfData = await finalData.ToPagedListAsync(pageNum, 12);

            foreach (var item in onePageOfData)
            {
                var specialOffer = await GetSpecialOfferDiscount(item.Id);

                if (specialOffer > 0)
                {
                    item.Discount = specialOffer;
                    item.IsSpecial = true;
                }
            }

            ViewBag.data = onePageOfData;
            ViewBag.sort = sort;
            ViewBag.keyword = keyword;

            return PartialView("_ProductList");
        }

        [Route("p/{key}")]
        public async Task<IActionResult> ShortLinkRedirect(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return BadRequest();
            }
            var i = await db.ShortLink.Where(a => a.ShortKey.Equals(key)).SingleOrDefaultAsync();
            if (i != null)
            {
                if (i.Type.Equals((int)ShortLinkType.Product))
                {
                    var p = await db.Product.AsNoTracking().SingleOrDefaultAsync(a => a.Id.Equals(i.ItemId));
                    string title = _linkTools.EncodePersianLink(p.Title);
                    return RedirectToAction("Product", "Home", new { id = p.Id, title });
                }
                return NoContent();
            }
            else
            {
                return NotFound();
            }
        }

        [Route("product/{id?}/{title?}")]
        public async Task<IActionResult> Product(int? id, string title)
        {
            //var thisProductTags = await db.ProductTag.Where(a => a.ProductId.Equals(1)).Select(a => a.TagId).ToListAsync();
            //var relatedProductIds = await db.ProductTag.Where(a => thisProductTags.Contains(a.TagId) && !a.ProductId.Equals(1)).Select(a => a.ProductId).Distinct().ToListAsync();
            if (id.HasValue)
            {
                var product = await db.Product.SingleOrDefaultAsync(a => a.Id.Equals(id.Value) && !string.IsNullOrEmpty(a.Picture) && a.ProductColors.Any() && a.ProductSizes.Any());
                if (product != null)
                {
                    product.ViewCount++;
                    db.Update(product);
                    try
                    {
                        await db.SaveChangesAsync();

                        var specialOffer = await GetSpecialOfferDiscount(id.Value);

                        if (specialOffer > 0)
                        {
                            product.Discount = specialOffer;
                        }
                    }
                    catch (Exception e)
                    {
                        throw e;
                    }

                    var backgrounds = await db.ProductPageBackground.AsNoTracking().Where(a => a.Status).OrderBy(a => a.Id).ToListAsync();
                    ViewData["PageBackground"] = backgrounds.ElementAt(new Random().Next(0, backgrounds.Count() - 1));

                    return View(product);
                }
                else
                {
                    TempData["msg"] = "محصول مورد نظر شما یافت نشد. |danger";
                    return RedirectToActionPermanent("Index");
                }
            }
            else
            {
                return NotFound();
            }
        }

        [HttpPost]
        public async Task<IActionResult> GetProductShortLink(int id)
        {
            var p = await db.ShortLink.Where(a => a.ItemId.Equals(id) && a.Type.Equals((int)ShortLinkType.Product)).SingleOrDefaultAsync();
            if (p != null)
            {
                return Json($"https://www.bioop.ir/p/{p.ShortKey}");
            }
            return Json(false);
        }

        [HttpPost]
        public async Task<IActionResult> AddToCart(int id, int color, int size)
        {
            var product = await db.Product.AsNoTracking().SingleOrDefaultAsync(a => a.Id.Equals(id) && a.Status);
            if (product != null)
            {
                if (!product.AvailabilityStatus)
                {
                    TempData["msg"] = "محصول مورد نظر شما موجود نیست |danger";
                    return Redirect(Request.Headers["Referer"].ToString());
                }
                var sizeDetail = await db.Size.AsNoTracking().SingleAsync(a => a.Id.Equals(size));
                var colorDetail = await db.ProductColor.AsNoTracking().SingleAsync(a => a.Id.Equals(color) && a.ProductId.Equals(id));

                if (User.Identity.IsAuthenticated)
                {
                    string userId = _userManager.GetUserId(User);
                    string cookieValue = PersianDateTime.Now.ToLongDateTimeInt().ToString();
                    HttpContext.Request.Cookies.TryGetValue("parsmvcBasket", out string cookie);
                    if (string.IsNullOrEmpty(cookie))
                    {
                        HttpContext.Response.Cookies.Append("parsmvcBasket", cookieValue, new CookieOptions
                        {
                            IsEssential = true,
                            Expires = DateTimeOffset.Now.AddDays(30),
                            HttpOnly = true,
                            Path = HttpContext.Request.PathBase.HasValue ? HttpContext.Request.PathBase.ToString() : "/",
                            Secure = HttpContext.Request.IsHttps
                        });
                    }
                    else
                    {
                        cookieValue = cookie;
                    }
                    var basket = await db.Order.SingleOrDefaultAsync(a => a.UserId.Equals(userId) && !a.IsFinally && a.Status.Equals((byte)OrderStatus.Initial));
                    if (basket != null)
                    {
                        var basketItem = basket.OrderDetails.Where(a => a.ProductId.Equals(id)).SingleOrDefault();
                        if (basketItem != null)
                        {
                            if (basketItem.Count + 1 > product.BasketLimit)
                            {
                                TempData["msg"] = "کافی نیست. این محصول در سبد خرید شما وجود دارد. لطفا دوباره درخواست نفرمائید. |danger";
                                return Redirect(Request.Headers["Referer"].ToString());
                            }
                            else
                            {
                                basketItem.Count += 1;
                                db.Update(basketItem);
                                try
                                {
                                    await db.SaveChangesAsync();
                                    TempData["msg"] = $"یک عدد از کالا با نام {product.Title} به سبد خرید شما افزوده شد. |success";
                                }
                                catch (Exception e)
                                {
                                    throw e;
                                }
                            }
                        }
                        else
                        {
                            var od = new OrderDetail
                            {
                                Count = 1,
                                Discount = product.Discount,
                                OrderId = basket.Id,
                                Price = product.Price,
                                ProductId = id,
                                Color = colorDetail.Title,
                                Size = $"{sizeDetail.Title} ({sizeDetail.Subtitle})"
                            };

                            var specialOffer = await GetSpecialOfferDiscount(id);

                            if (specialOffer > 0)
                            {
                                od.Discount = specialOffer;
                            }

                            db.Add(od);
                            try
                            {
                                await db.SaveChangesAsync();
                                TempData["msg"] = $"یک عدد از کالا با نام {product.Title} به سبد خرید شما افزوده شد. |success";
                            }
                            catch (Exception e)
                            {
                                throw e;
                            }
                        }

                        //calc post price
                        var totalPrice = basket.OrderDetails.Sum(a => a.Price * a.Count);
                        var discount = totalPrice * (basket.OrderDetails.Sum(a => a.Price * a.Count * a.Discount) / totalPrice) / 100;

                        basket.PostPrice = await CalcPostPrice(totalPrice, discount);
                        db.Update(basket);
                        await db.SaveChangesAsync();
                    }
                    else
                    {
                        Order o = new Order
                        {
                            Date = DateTime.Now,
                            IsFinally = false,
                            Status = (byte)OrderStatus.Initial,
                            UserId = userId,
                            CookieValue = cookieValue,
                            LastUpdate = DateTime.Now
                        };
                        db.Add(o);

                        var od = new OrderDetail
                        {
                            Count = 1,
                            Discount = product.Discount,
                            OrderId = o.Id,
                            Price = product.Price,
                            ProductId = id,
                            Color = colorDetail.Title,
                            Size = $"{sizeDetail.Title} ({sizeDetail.Subtitle})"
                        };

                        var specialOffer = await GetSpecialOfferDiscount(id);

                        if (specialOffer > 0)
                        {
                            od.Discount = specialOffer;
                        }

                        db.Add(od);
                        try
                        {
                            await db.SaveChangesAsync();

                            //calc post price
                            var b = await db.Order.FindAsync(o.Id);
                            var totalPrice = b.OrderDetails.Sum(a => a.Price * a.Count);
                            var discount = totalPrice * (b.OrderDetails.Sum(a => a.Price * a.Count * a.Discount) / totalPrice) / 100;

                            b.PostPrice = await CalcPostPrice(totalPrice, discount);
                            db.Update(b);

                            await db.SaveChangesAsync();

                            TempData["msg"] = $"یک عدد از کالا با نام {product.Title} به سبد خرید شما افزوده شد. |success";
                        }
                        catch (Exception e)
                        {
                            throw e;
                        }
                    }
                }
                else
                {
                    string cookieValue = PersianDateTime.Now.ToLongDateTimeInt().ToString();
                    HttpContext.Request.Cookies.TryGetValue("parsmvcBasket", out string cookie);
                    if (string.IsNullOrEmpty(cookie))
                    {
                        HttpContext.Response.Cookies.Append("parsmvcBasket", cookieValue, new CookieOptions
                        {
                            IsEssential = true,
                            Expires = DateTimeOffset.Now.AddDays(30),
                            HttpOnly = true,
                            Path = HttpContext.Request.PathBase.HasValue ? HttpContext.Request.PathBase.ToString() : "/",
                            Secure = HttpContext.Request.IsHttps
                        });
                    }
                    else
                    {
                        cookieValue = cookie;
                    }
                    var basket = await db.Order.SingleOrDefaultAsync(a => a.CookieValue.Equals(cookieValue) && !a.IsFinally && a.Status.Equals((byte)OrderStatus.Initial));
                    if (basket != null)
                    {
                        var basketItem = basket.OrderDetails.Where(a => a.ProductId.Equals(id)).SingleOrDefault();
                        if (basketItem != null)
                        {
                            if (basketItem.Count + 1 > product.BasketLimit)
                            {
                                TempData["msg"] = "کافی نیست. این محصول در سبد خرید شما وجود دارد. لطفا دوباره درخواست نفرمائید. |danger";
                                return Redirect(Request.Headers["Referer"].ToString());
                            }
                            else
                            {
                                basketItem.Count += 1;
                                db.Update(basketItem);
                                try
                                {
                                    await db.SaveChangesAsync();
                                    TempData["msg"] = $"یک عدد از کالا با نام {product.Title} به سبد خرید شما افزوده شد. |success";
                                }
                                catch (Exception e)
                                {
                                    throw e;
                                }
                            }
                        }
                        else
                        {
                            var od = new OrderDetail
                            {
                                Count = 1,
                                Discount = product.Discount,
                                OrderId = basket.Id,
                                Price = product.Price,
                                ProductId = id,
                                Color = colorDetail.Title,
                                Size = $"{sizeDetail.Title} ({sizeDetail.Subtitle})"
                            };

                            var specialOffer = await GetSpecialOfferDiscount(id);

                            if (specialOffer > 0)
                            {
                                od.Discount = specialOffer;
                            }

                            db.Add(od);
                            try
                            {
                                await db.SaveChangesAsync();
                                TempData["msg"] = $"یک عدد از کالا با نام {product.Title} به سبد خرید شما افزوده شد. |success";
                            }
                            catch (Exception e)
                            {
                                throw e;
                            }
                        }

                        //calc post price
                        var totalPrice = basket.OrderDetails.Sum(a => a.Price * a.Count);
                        var discount = totalPrice * (basket.OrderDetails.Sum(a => a.Price * a.Count * a.Discount) / totalPrice) / 100;

                        basket.PostPrice = await CalcPostPrice(totalPrice, discount);
                        db.Update(basket);
                        await db.SaveChangesAsync();
                    }
                    else
                    {
                        Order o = new Order
                        {
                            Id = Guid.NewGuid().ToString(),
                            Date = DateTime.Now,
                            IsFinally = false,
                            Status = (byte)OrderStatus.Initial,
                            CookieValue = cookieValue
                        };
                        o.LastUpdate = o.Date;
                        db.Add(o);

                        var od = new OrderDetail
                        {
                            Count = 1,
                            OrderId = o.Id,
                            Price = product.Price,
                            Discount = product.Discount,
                            ProductId = product.Id,
                            Color = colorDetail.Title,
                            Size = $"{sizeDetail.Title} ({sizeDetail.Subtitle})"
                        };

                        var specialOffer = await GetSpecialOfferDiscount(id);

                        if (specialOffer > 0)
                        {
                            od.Discount = specialOffer;
                        }

                        db.Add(od);

                        try
                        {
                            await db.SaveChangesAsync();

                            //calc post price
                            var b = await db.Order.FindAsync(o.Id);
                            var totalPrice = b.OrderDetails.Sum(a => a.Price * a.Count);
                            var discount = totalPrice * (b.OrderDetails.Sum(a => a.Price * a.Count * a.Discount) / totalPrice) / 100;

                            b.PostPrice = await CalcPostPrice(totalPrice, discount);
                            db.Update(b);

                            await db.SaveChangesAsync();

                            TempData["msg"] = $"یک عدد از کالا با نام {product.Title} به سبد خرید شما افزوده شد. |success";
                        }
                        catch (Exception e)
                        {
                            throw e;
                        }
                    }
                }
            }
            else
            {
                TempData["msg"] = "درخواست شما غیر مجاز است. |danger";
                return Redirect(Request.Headers["Referer"].ToString());
            }

            return RedirectToAction("Cart");
        }

        [HttpPost]
        public async Task<IActionResult> AddToWish(int productId)
        {
            string msg = "درخواست غیر مجاز است.";
            string status = "danger";

            string userId = _userManager.GetUserId(User);
            if (!await db.Wishlist.AsNoTracking().AnyAsync(a => a.UserId.Equals(userId) && a.ProductId.Equals(productId)))
            {
                db.Add(new Wishlist
                {
                    ProductId = productId,
                    UserId = userId
                });
                try
                {
                    await db.SaveChangesAsync();
                    msg = "کالا با موفقیت به لیست علاقه مندی های شما اضافه شد.";
                    status = "success";
                }
                catch (Exception)
                {
                    msg = "خطا در برقراری ارتباط با پایگاه داده. لطفا لحظاتی دیگر دوباره امتحان کنید.";
                }
            }
            return Json(new { msg, status });
        }

        [HttpGet]
        [Route("cart")]
        public async Task<IActionResult> Cart()
        {
            Order order;
            if (User.Identity.IsAuthenticated)
            {
                string userId = _userManager.GetUserId(User);
                order = await db.Order.SingleOrDefaultAsync(a => a.UserId.Equals(userId) && !a.IsFinally && a.Status.Equals((byte)OrderStatus.Initial));
            }
            else
            {
                HttpContext.Request.Cookies.TryGetValue("parsmvcBasket", out string cookie);
                if (!string.IsNullOrEmpty(cookie))
                {
                    order = await db.Order.SingleOrDefaultAsync(a => a.CookieValue.Equals(cookie) && !a.IsFinally && a.Status.Equals((byte)OrderStatus.Initial));
                }
                else
                {
                    order = null;
                }
            }
            //Checking inventory and price of products
            if (order != null)
            {
                if (!order.OrderDetails.Any())
                {
                    db.Order.Remove(order);
                    try
                    {
                        await db.SaveChangesAsync();
                        order = null;
                    }
                    catch (Exception)
                    {
                        throw;
                    }
                }
                if (order.Date.AddDays(30) < DateTime.Now)
                {
                    db.Order.Remove(order);
                    try
                    {
                        await db.SaveChangesAsync();
                        order = null;
                    }
                    catch (Exception)
                    {
                        throw;
                    }
                }
                else
                {
                    var cache = _memoryCache.Get("cartId");
                    if (cache == null)
                    {
                        var opt = new MemoryCacheEntryOptions
                        {
                            SlidingExpiration = TimeSpan.FromMinutes(10),
                            Priority = CacheItemPriority.High
                        };
                        _memoryCache.Set("cartId", order.Id, opt);
                    }

                    bool save = false;
                    List<OrderDetail> itemsToRemove = new List<OrderDetail>();
                    List<OrderDetail> itemsToUpdate = new List<OrderDetail>();

                    foreach (var item in order.OrderDetails)
                    {
                        var product = await db.Product.AsNoTracking().Where(a => a.Id.Equals(item.ProductId)).Select(a => new { a.Price, a.Discount, a.AvailabilityStatus }).SingleAsync();
                        if (product.Price != item.Price)
                        {
                            item.Price = product.Price;
                            itemsToUpdate.Add(item);
                        }
                        if (product.Discount != item.Discount)
                        {
                            item.Discount = product.Discount;
                            itemsToUpdate.Add(item);
                        }
                        if (!product.AvailabilityStatus)
                        {
                            itemsToRemove.Add(item);
                        }

                        var specialOffer = await GetSpecialOfferDiscount(item.ProductId);
                        if (specialOffer > 0)
                        {
                            item.Discount = specialOffer;
                            itemsToUpdate.Add(item);
                        }
                    }
                    if (itemsToUpdate.Count > 0)
                    {
                        db.OrderDetail.UpdateRange(itemsToUpdate);
                        save = true;
                    }
                    if (itemsToRemove.Count > 0)
                    {
                        db.OrderDetail.RemoveRange(itemsToRemove);
                        save = true;
                    }
                    if (save)
                    {
                        //calc post price
                        var totalPrice = order.OrderDetails.Sum(a => a.Price * a.Count);
                        var discount = totalPrice * (order.OrderDetails.Sum(a => a.Price * a.Count * a.Discount) / totalPrice) / 100;

                        order.PostPrice = await CalcPostPrice(totalPrice, discount);
                        db.Update(order);

                        try
                        {
                            await db.SaveChangesAsync();
                        }
                        catch (Exception)
                        {
                            throw;
                        }
                    }
                }
            }
            var config = await db.Config.AsNoTracking().Select(a => new { a.ShippingPrice, a.FreeShippingLimit }).SingleAsync();
            ViewData["ShippingPrice"] = config.ShippingPrice;
            ViewData["FreeShippingLimit"] = config.FreeShippingLimit;
            return View(order);
        }

        [HttpPost]
        public async Task<IActionResult> CartActions(string orderId, string itemId, int act, int? count)
        {
            Order order = await db.Order.FindAsync(orderId);
            if (order == null)
            {
                return BadRequest();
            }

            var config = await db.Config.AsNoTracking().Select(a => new { a.ShippingPrice, a.FreeShippingLimit }).SingleAsync();
            ViewData["ShippingPrice"] = config.ShippingPrice;
            ViewData["FreeShippingLimit"] = config.FreeShippingLimit;

            var item = order.OrderDetails.Where(a => a.Id.Equals(itemId)).Single();
            if (act == 1)
            {
                if (item.Product.BasketLimit >= count.Value)
                {
                    item.Count = count.Value;
                    db.Update(item);
                }
                else if (item.Product.BasketLimit == 0)
                {
                    db.OrderDetail.Remove(item);
                }
                else if (!item.Product.AvailabilityStatus)
                {
                    db.OrderDetail.Remove(item);
                }
                else
                {
                    item.Count = item.Product.BasketLimit;
                    db.Update(item);
                }

                //calc post price
                var totalPrice = order.OrderDetails.Sum(a => a.Price * a.Count);
                var discount = totalPrice * (order.OrderDetails.Sum(a => a.Price * a.Count * a.Discount) / totalPrice) / 100;

                order.PostPrice = await CalcPostPrice(totalPrice, discount);
                db.Update(order);

                try
                {
                    await db.SaveChangesAsync();
                }
                catch (Exception)
                {
                    throw;
                }
            }
            else
            {
                db.OrderDetail.Remove(item);
                bool orderHasDetail = await db.OrderDetail.AnyAsync(a => a.OrderId.Equals(orderId) && !a.Id.Equals(itemId));
                if (!orderHasDetail)
                {
                    db.Remove(order);
                    HttpContext.Request.Cookies.TryGetValue("parsmvcBasket", out string cookie);
                    if (!string.IsNullOrEmpty(cookie))
                    {
                        HttpContext.Response.Cookies.Delete("parsmvcBasket");
                    }
                }
                else
                {
                    //calc post price
                    var totalPrice = order.OrderDetails.Sum(a => a.Price * a.Count);
                    var discount = totalPrice * (order.OrderDetails.Sum(a => a.Price * a.Count * a.Discount) / totalPrice) / 100;

                    order.PostPrice = await CalcPostPrice(totalPrice, discount);
                    db.Update(order);
                }
                try
                {
                    await db.SaveChangesAsync();
                    if (!orderHasDetail)
                    {
                        return PartialView("_Cart");
                    }
                }
                catch (Exception)
                {
                    throw;
                }
            }
            return PartialView("_Cart", order);
        }

        [HttpGet]
        [Authorize]
        [Route("cart/shipping")]
        public async Task<IActionResult> Shipping()
        {
            var cache = _memoryCache.Get("cartId");
            if (cache != null)
            {
                string cartId = (string)cache;
                if (await db.OrderDetail.AnyAsync(a => a.OrderId.Equals(cartId)))
                {
                    var cart = await db.Order.SingleOrDefaultAsync(a => a.Id.Equals(cartId) && !a.IsFinally);
                    string userId = _userManager.GetUserId(User);

                    var totalPrice = cart.OrderDetails.Sum(a => a.Price * a.Count);
                    var discount = totalPrice * (cart.OrderDetails.Sum(a => a.Price * a.Count * a.Discount) / totalPrice) / 100;

                    cart.PostPrice = await CalcPostPrice(totalPrice, discount);

                    ViewData["cart"] = cart;
                    return View(await db.Address.Where(a => a.UserId.Equals(userId)).ToListAsync());
                }
                else
                {
                    TempData["msg"] = "درخواست شما مجاز نیست. سبد خرید شما خالی می باشد. |danger";
                    return RedirectToAction("Cart");
                }
            }
            else
            {
                TempData["msg"] = "بیش از 10 دقیقه از آخرین فعالیت شما گذشته است. لطفا دوباره درخواست نمائید. |danger";
                return RedirectToAction("Cart");
            }
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> SetOrderAddress(int? id, string oId)
        {
            string msg = "درخواست شما غیر مجاز است";
            string status = "danger";

            if (!id.HasValue || string.IsNullOrWhiteSpace(oId))
            {
                return Json(new { msg, status });
            }

            var userId = _userManager.GetUserId(User);

            if (!await db.Address.AnyAsync(a => a.Id.Equals(id.Value) && a.UserId.Equals(userId)) || !await db.Order.AnyAsync(a => a.Id.Equals(oId) && userId.Equals(userId)))
            {
                return Json(new { msg, status });
            }
            var address = await db.Address.FindAsync(id.Value);
            var order = await db.Order.FindAsync(oId);
            var portal = await db.PaymentPortal.AsNoTracking().Where(a => a.Status).OrderBy(a => a.Id).FirstAsync();

            order.AddressId = id.Value;
            order.Address = address.PostalAddress;
            order.City = address.City.Name;
            order.State = address.State.Name;
            order.PostalCode = address.PostalCode;
            order.ReceiverName = address.ReceiverName;
            order.PhoneNumber = address.PhoneNumber;
            order.LastUpdate = DateTime.Now;
            order.PaymentPortalId = portal.Id;
            db.Update(order);
            try
            {
                await db.SaveChangesAsync();
                msg = "آدرس انتخابی شما برای این سبد خرید ثبت شد. برای نهایی سازی سفارش بر روی دکمه تأیید و ادامه کلیک کنید.";
                status = "success";
                return Json(new { msg, status });
            }
            catch (Exception)
            {
                msg = "سرور مشغول است. لطفا دوباره امتحان کنید.";
                return Json(new { msg, status });
            }
        }

        [HttpGet]
        [Authorize]
        [Route("cart/checkout")]
        public async Task<IActionResult> Checkout()
        {
            var cache = _memoryCache.Get("cartId");
            if (cache != null)
            {
                string cartId = (string)cache;
                if (await db.OrderDetail.AnyAsync(a => a.OrderId.Equals(cartId)))
                {
                    string userId = _userManager.GetUserId(User);

                    var cart = await db.Order.SingleOrDefaultAsync(a => a.Id.Equals(cartId) && !a.IsFinally);
                    if (!cart.AddressId.HasValue)
                    {
                        TempData["msg"] = "درخواست شما مجاز نیست. |danger";
                        return RedirectToAction("Cart");
                    }

                    var address = await db.Address.SingleOrDefaultAsync(a => a.Id.Equals(cart.AddressId.Value) && a.UserId.Equals(userId));
                    if (address == null)
                    {
                        TempData["msg"] = "درخواست شما مجاز نیست. |danger";
                        return RedirectToAction("Cart");
                    }

                    var totalPrice = cart.OrderDetails.Sum(a => a.Price * a.Count);
                    var discount = totalPrice * (cart.OrderDetails.Sum(a => a.Price * a.Count * a.Discount) / totalPrice) / 100;

                    cart.PostPrice = await CalcPostPrice(totalPrice, discount);

                    var portal = await db.PaymentPortal.AsNoTracking().Where(a => a.Status).OrderBy(a => a.Id).FirstAsync();

                    cart.PaymentPortalId = portal.Id;
                    cart.Address = address.PostalAddress;
                    cart.City = address.City.Name;
                    cart.State = address.State.Name;
                    cart.PostalCode = address.PostalCode;
                    cart.ReceiverName = address.ReceiverName;
                    cart.PhoneNumber = address.PhoneNumber;
                    cart.LastUpdate = DateTime.Now;
                    db.Update(cart);
                    try
                    {
                        await db.SaveChangesAsync();
                    }
                    catch (Exception)
                    {
                        TempData["msg"] = "خطای برقراری ارتباط با سرور. لطفا دوباره امتحان نمائید. |danger";
                        return RedirectToAction("Cart");
                    }
                    ViewData["Portals"] = await db.PaymentPortal.AsNoTracking().Where(a => a.Status).OrderBy(a => a.Title).ToListAsync();
                    return View(cart);
                }
                else
                {
                    TempData["msg"] = "درخواست شما مجاز نیست. سبد خرید شما خالی می باشد. |danger";
                    return RedirectToAction("Cart");
                }
            }
            else
            {
                TempData["msg"] = "بیش از 10 دقیقه از آخرین فعالیت شما گذشته است. لطفا دوباره درخواست نمائید. |danger";
                return RedirectToAction("Cart");
            }
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> Payment(int portal)
        {
            var cache = _memoryCache.Get("cartId");
            if (cache != null)
            {
                string userId = _userManager.GetUserId(User);
                string cartId = (string)cache;
                var order = await db.Order.FindAsync(cartId);
                //Checking inventory and price of products
                if (order != null)
                {
                    bool save = false;
                    List<OrderDetail> itemsToRemove = new List<OrderDetail>();
                    List<OrderDetail> itemsToUpdate = new List<OrderDetail>();

                    foreach (var item in order.OrderDetails)
                    {
                        var product = await db.Product.AsNoTracking().Where(a => a.Id.Equals(item.ProductId)).Select(a => new { a.Price, a.Discount, a.AvailabilityStatus }).SingleAsync();
                        if (product.Price != item.Price)
                        {
                            item.Price = product.Price;
                            itemsToUpdate.Add(item);
                        }
                        if (product.Discount != item.Discount)
                        {
                            item.Discount = product.Discount;
                            itemsToUpdate.Add(item);
                        }
                        if (!product.AvailabilityStatus)
                        {
                            itemsToRemove.Add(item);
                        }

                        var specialOffer = await GetSpecialOfferDiscount(item.ProductId);
                        if (specialOffer > 0)
                        {
                            item.Discount = specialOffer;
                            itemsToUpdate.Add(item);
                        }
                    }

                    if (itemsToUpdate.Count > 0)
                    {
                        db.OrderDetail.UpdateRange(itemsToUpdate);
                        save = true;
                    }

                    if (itemsToRemove.Count > 0)
                    {
                        db.OrderDetail.RemoveRange(itemsToRemove);
                        save = true;
                    }

                    if (save)
                    {
                        try
                        {
                            await db.SaveChangesAsync();
                            TempData["msg"] = "با عرض پوزش در حال حاضر، موجودی تعدادی از کالا ها کمتر از تعداد درخواستی شما است یا تغییری در میزان قیمت به وجود آمده است. لطفا دوباره بررسی نمائید و در صورت تایید سفارش را تکمیل کنید. |danger";
                            return RedirectToAction("Cart");
                        }
                        catch (Exception)
                        {
                            throw;
                        }
                    }

                    var price = order.OrderDetails.Sum(a => a.Price * a.Count);

                    var discount = price * (order.OrderDetails.Sum(a => a.Price * a.Count * a.Discount) / price) / 100;

                    var postPrice = order.PostPrice.Value;

                    var totalPrice = price + postPrice - discount;

                    order.LastUpdate = DateTime.Now;
                    order.PaymentAmount = totalPrice;

                    var portals = await db.PaymentPortal.AsNoTracking().Where(a => a.Status).ToListAsync();

                    if (portal == portals.Where(a => a.Title.Contains("زرین")).Single().Id)
                    {
                        var callbackUrl = Url.Action("PaymentVerification", "Home", new { order.Id, portal });
                        var payment = new ZarinpalSandbox.Payment(Convert.ToInt32(totalPrice));
                        var conf = await db.Config.AsNoTracking().Select(a => new { a.Domain, a.Tel, a.Email }).FirstAsync();
                        ZarinpalSandbox.Models.PaymentRequestResponse res = await payment.PaymentRequest("پرداخت فاکتور فروشگاه اینترنتی بیوپ", $"{conf.Domain}{callbackUrl}", conf.Email, conf.Tel);
                        if (res.Status == 100)
                        {
                            order.PaymentPortalId = portal;
                            order.AuthCode = res.Authority.TrimStart('0');
                            try
                            {
                                await db.SaveChangesAsync();
                                return Redirect(res.Link);
                            }
                            catch (Exception)
                            {
                                TempData["msg"] = "خطای ارتباط با سرور |danger";
                                return RedirectToAction("Cart");
                            }
                        }
                        else
                        {
                            string err = "";
                            err = res.Status switch
                            {
                                -1 => "اطلاعات ارسال شده ناقص است.",
                                -2 => "IP و يا مرچنت كد پذيرنده صحيح نيست.",
                                -3 => "با توجه به محدوديت هاي شاپرك امكان پرداخت با رقم درخواست شده ميسر نمي باشد.",
                                -4 => "سطح تاييد پذيرنده پايين تر از سطح نقره اي است.",
                                -11 => "درخواست مورد نظر يافت نشد.",
                                -12 => "امكان ويرايش درخواست ميسر نمي باشد.",
                                -21 => "هيچ نوع عمليات مالي براي اين تراكنش يافت نشد.",
                                -22 => "تراكنش نا موفق ميباشد.",
                                -33 => "رقم تراكنش با رقم پرداخت شده مطابقت ندارد.",
                                -34 => "سقف تقسيم تراكنش از لحاظ تعداد يا رقم عبور نموده است.",
                                -40 => "اجازه دسترسي به متد مربوطه وجود ندارد.",
                                -41 => "اطلاعات ارسال شده مربوط به AdditionalData غيرمعتبر مي باشد.",
                                -42 => "مدت زمان معتبر طول عمر شناسه پرداخت بايد بين 30 دقيه تا 45 روز مي باشد.",
                                -54 => "درخواست مورد نظر آرشيو شده است.",
                                -101 => "عمليات پرداخت موفق بوده و قبلا PaymentVerification تراكنش انجام شده است.",
                                _ => "خطای تعریف نشده رخ داده است.",
                            };
                            TempData["msg"] = $"{err} |danger";
                            return RedirectToAction("Cart");
                        }
                    }
                    else
                    {
                        TempData["msg"] = "خطای نا شناخته |danger";
                        return RedirectToAction("Cart");
                    }
                }
                else
                {
                    TempData["msg"] = "بیش از 10 دقیقه از آخرین فعالیت شما گذشته است. لطفا دوباره درخواست نمائید. |danger";
                    return RedirectToAction("Cart");
                }
            }
            else
            {
                TempData["msg"] = "بیش از 10 دقیقه از آخرین فعالیت شما گذشته است. لطفا دوباره درخواست نمائید. |danger";
                return RedirectToAction("Cart");
            }
        }

        [Route("{action:slugify}/{id}/{portal}")]
        public async Task<IActionResult> PaymentVerification(string id, int portal)
        {
            var portals = await db.PaymentPortal.AsNoTracking().Where(a => a.Status).ToListAsync();

            if (portal == portals.Where(a => a.Title.Contains("زرین")).Single().Id)
            {
                var status = HttpContext.Request.Query["Status"];
                if (!string.IsNullOrWhiteSpace(status) && status.ToString().ToLower() == "ok" && !string.IsNullOrWhiteSpace(HttpContext.Request.Query["Authority"]))
                {
                    string authority = HttpContext.Request.Query["Authority"].ToString();
                    var order = await db.Order.SingleOrDefaultAsync(a => a.Id.Equals(id) && a.AuthCode.Equals(authority.TrimStart('0')) && !a.IsFinally);
                    if (order != null)
                    {
                        var payment = new ZarinpalSandbox.Payment(Convert.ToInt32(order.PaymentAmount.Value));
                        ZarinpalSandbox.Models.PaymentVerificationResponse res = await payment.Verification(authority);
                        if (res.Status == 100)
                        {
                            //generating order number
                            var config = await db.Config.FirstAsync();
                            order.OrderNumber = config.OrderNumber.ToString();
                            config.OrderNumber = config.OrderNumber + 1;
                            db.Update(config);
                            //end 
                            order.RefId = res.RefId.ToString();
                            order.PaymentDate = DateTime.Now;
                            order.IsFinally = true;
                            order.Status = (byte)OrderStatus.PaymentDone;
                            db.Update(order);
                            try
                            {
                                await db.SaveChangesAsync();
                                //var r = await _smsSender.SendPattern(order.User.PhoneNumber, $"{order.User.Firstname} {order.User.Lastname}", "order0");
                                HttpContext.Request.Cookies.TryGetValue("parsmvcBasket", out string cookie);
                                if (!string.IsNullOrEmpty(cookie))
                                {
                                    HttpContext.Response.Cookies.Delete("parsmvcBasket");
                                }
                                ViewData["result"] = $"{order.RefId}|ok";
                            }
                            catch (Exception)
                            {
                                ViewData["result"] = $"خطای ارتباط با سرور رخ داده است. در صورت کسر وجه با فروشگاه تماس حاصل فرمائید. کد پیگیری: {authority.TrimStart('0')}|nok";
                            }
                        }
                        else
                        {
                            string err = "";
                            err = res.Status switch
                            {
                                -1 => "اطلاعات ارسال شده ناقص است.",
                                -2 => "IP و يا مرچنت كد پذيرنده صحيح نيست.",
                                -3 => "با توجه به محدوديت هاي شاپرك امكان پرداخت با رقم درخواست شده ميسر نمي باشد.",
                                -4 => "سطح تاييد پذيرنده پايين تر از سطح نقره اي است.",
                                -11 => "درخواست مورد نظر يافت نشد.",
                                -12 => "امكان ويرايش درخواست ميسر نمي باشد.",
                                -21 => "هيچ نوع عمليات مالي براي اين تراكنش يافت نشد.",
                                -22 => "تراكنش نا موفق ميباشد.",
                                -33 => "رقم تراكنش با رقم پرداخت شده مطابقت ندارد.",
                                -34 => "سقف تقسيم تراكنش از لحاظ تعداد يا رقم عبور نموده است.",
                                -40 => "اجازه دسترسي به متد مربوطه وجود ندارد.",
                                -41 => "اطلاعات ارسال شده مربوط به AdditionalData غيرمعتبر مي باشد.",
                                -42 => "مدت زمان معتبر طول عمر شناسه پرداخت بايد بين 30 دقيه تا 45 روز مي باشد.",
                                -54 => "درخواست مورد نظر آرشيو شده است.",
                                -101 => "عمليات پرداخت موفق بوده و قبلا PaymentVerification تراكنش انجام شده است.",
                                _ => "خطای تعریف نشده رخ داده است.",
                            };
                            ViewData["result"] = $"{err}|nok";
                        }
                        return View();
                    }
                    else
                    {
                        return NotFound();
                    }
                }
                else
                {
                    ViewData["result"] = "پرداخت ناموفق|nok";
                    return View();
                }
            }
            return BadRequest();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        #region functions
        private async Task<double> CalcPostPrice(double totalPrice, double discount)
        {
            var config = await db.Config.AsNoTracking().Select(a => new { a.ShippingPrice, a.FreeShippingLimit }).SingleAsync();
            if (totalPrice - discount < config.FreeShippingLimit)
            {
                return config.ShippingPrice;
            }
            else
            {
                return 0.00;
            }
        }

        private async Task<int> GetSpecialOfferDiscount(int productId)
        {
            var specialOffer = await (from a in db.SpecialOfferQueue
                                      join b in db.SpecialOfferQueueDetail on a.Id equals b.Id
                                      where a.IsActive && a.Status && b.ProductId.Equals(productId)
                                      select b).AsNoTracking().SingleOrDefaultAsync();

            if (specialOffer != null)
                return specialOffer.OffPercent;
            else
                return 0;
        }
        #endregion
    }
}
