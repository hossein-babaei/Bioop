using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Bioop.Data;
using Bioop.Models;
using Helpers;
using MD.PersianDateTime.Standard;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ResizeImageASPNETCore;
using X.PagedList;

namespace PMVC.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly BioopContext db;
        private readonly ILinkTools _linkTools;
        private readonly IWebHostEnvironment _environment;
        private readonly IHttpContextAccessor _httpContext;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminController(
            BioopContext context,
            ILinkTools linkTools,
            IWebHostEnvironment environment,
            IHttpContextAccessor accessor,
            RoleManager<IdentityRole> roleManager,
            UserManager<ApplicationUser> userManager)
        {
            db = context;
            _linkTools = linkTools;
            _environment = environment;
            _httpContext = accessor;
            _roleManager = roleManager;
            _userManager = userManager;
        }

        [HttpPost]
        public async Task<JsonResult> CreateRole(string name)
        {
            IdentityRole i = new IdentityRole
            {
                Name = name
            };
            var res = await _roleManager.CreateAsync(i);
            if (res.Succeeded)
                return Json(true);
            else
                return Json(false);
        }

        [HttpPost]
        public async Task<JsonResult> AddToRole(string id)
        {
            var user = await _userManager.FindByNameAsync(id);
            if (user != null)
            {
                var res = await _userManager.AddToRoleAsync(user, "Admin");
                if (res.Succeeded)
                    return Json(true);
                else
                    return Json(false);
            }
            return Json(false);
        }

        [HttpPost]
        public ActionResult CkEditor(IFormFile upload, string CKEditorFuncNum, string CKEditor, string langCode)
        {
            if (upload.Length <= 0) return null;

            if (!Directory.Exists(Path.Combine(_environment.WebRootPath, "img\\upload")))
            {
                Directory.CreateDirectory(Path.Combine(_environment.WebRootPath, "img\\upload"));
            }

            string name = Path.GetRandomFileName();
            string ext = Path.GetExtension(upload.FileName).ToLower();

            var fileName = name + ext;
            var path = Path.Combine(_environment.WebRootPath, "img\\upload", fileName);

            using (var stream = new FileStream(path, FileMode.Create))
            {
                upload.CopyTo(stream);
            }
            //-saving to database
            var uf = new UploadedFiles
            {
                Name = name,
                Type = ext
            };
            db.UploadedFiles.Add(uf);
            try
            {
                db.SaveChanges();
            }
            catch (DbUpdateException)
            {
                System.IO.File.Delete(path);
                return StatusCode(404);
            }
            //-
            var url = $"{"/img/upload/"}{fileName}";

            return Json(new { uploaded = true, url });
        }

        public IActionResult Index()
        {
            string ip = _httpContext.HttpContext?.Connection?.RemoteIpAddress?.ToString();
            ViewData["ip"] = ip;
            return View();
        }

        [HttpPost]
        [ResponseCache(Duration = 60)]
        public async Task<JsonResult> AdminNotifications()
        {
            var orders = db.Order.AsNoTracking().Where(a => a.IsFinally);
            int order1 = await orders.Where(a => a.Status.Equals((byte)OrderStatus.PaymentDone)).CountAsync();
            int order2 = await orders.Where(a => a.Status.Equals((byte)OrderStatus.Proccessing)).CountAsync();
            int order3 = await orders.Where(a => a.Status.Equals((byte)OrderStatus.Sent)).CountAsync();

            int contacts = await db.ContactUs.AsNoTracking().Where(a => !a.Status).CountAsync();

            int sum = contacts + order1 + order2 + order3;
            return Json(new { contacts, order1, order2, order3, sum });
        }

        [Route("{controller:slugify}/{action:slugify}/{color}")]
        public async Task<IActionResult> ChangeTheme(string color)
        {
            string userId = _userManager.GetUserId(User);
            var theme = await db.AdminTheme.SingleOrDefaultAsync(a => a.UserId.Equals(userId));
            if (theme != null)
            {
                theme.Theme = color;
                db.Update(theme);
            }
            else
            {
                db.Add(new AdminTheme
                {
                    Theme = color,
                    UserId = userId
                });
            }

            HttpContext.Request.Cookies.TryGetValue("parsmvcTheme", out string cookie);
            if (!string.IsNullOrWhiteSpace(cookie))
            {
                if (HttpContext.Request.Cookies.ContainsKey("parsmvcTheme"))
                {
                    HttpContext.Response.Cookies.Delete("parsmvcTheme");
                }
            }
            HttpContext.Response.Cookies.Append("parsmvcTheme", color, new CookieOptions
            {
                IsEssential = true,
                Expires = DateTimeOffset.Now.AddYears(1),
                HttpOnly = true,
                Path = HttpContext.Request.PathBase.HasValue ? HttpContext.Request.PathBase.ToString() : "/",
                Secure = HttpContext.Request.IsHttps
            });
            await db.SaveChangesAsync();
            return Redirect(Request.Headers["Referer"].ToString());
        }

        [HttpGet]
        public async Task<IActionResult> MainMenu()
        {
            return View(await db.MainMenu.OrderBy(a => a.Sort).ToListAsync());
        }

        [HttpPost]
        public async Task<IActionResult> MainMenu(MainMenu m)
        {
            if (ModelState.IsValid)
            {
                if (await db.MainMenu.AnyAsync(a => a.Sort.Equals(m.Sort)))
                {
                    TempData["msg"] = "عملیات با خطا مواجه شد. جزئیات: ترتیب انتخابی شما از قبل ثبت شده است. |danger";
                    return Redirect(Request.Headers["Referer"].ToString());
                }

                db.Add(m);
                try
                {
                    await db.SaveChangesAsync();
                    TempData["msg"] = "فایل با موفقیت جایگزین شد. |success";
                }
                catch (Exception e)
                {
                    TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                }
            }
            else
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. جزئیات: خطای اعتبار سنجی فرم رخ داده است؛ لطفا فرم را بررسی کنید. |danger";
            }
            return Redirect(Request.Headers["Referer"].ToString());
        }

        [HttpGet]
        public async Task<PartialViewResult> EditMainMenu(int id)
        {
            return PartialView("~/Views/Admin/Edit/MainMenu.cshtml", await db.MainMenu.FindAsync(id));
        }

        [HttpPost]
        public async Task<IActionResult> EditMainMenu(MainMenu m)
        {
            if (ModelState.IsValid)
            {
                if (await db.MainMenu.AnyAsync(a => a.Sort.Equals(m.Sort) && !a.Id.Equals(m.Id)))
                {
                    TempData["msg"] = "عملیات با خطا مواجه شد. جزئیات: ترتیب انتخابی شما از قبل ثبت شده است. |danger";
                    return Redirect(Request.Headers["Referer"].ToString());
                }

                var item = await db.MainMenu.FindAsync(m.Id);
                item.Href = m.Href;
                item.Title = m.Title;
                item.Sort = m.Sort;
                item.Status = m.Status;

                db.Update(item);

                try
                {
                    await db.SaveChangesAsync();
                    TempData["msg"] = "فایل با موفقیت جایگزین شد. |success";
                }
                catch (Exception e)
                {
                    TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                }
            }
            else
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. جزئیات: خطای اعتبار سنجی فرم رخ داده است؛ لطفا فرم را بررسی کنید. |danger";
            }
            return Redirect(Request.Headers["Referer"].ToString());
        }

        [HttpGet]
        public async Task<IActionResult> Config()
        {
            return View(await db.Config.AsNoTracking().FirstAsync());
        }

        [HttpPost]
        public async Task<JsonResult> Config(Config c, string PromoDateString)
        {
            string status;
            string msg;
            if (ModelState.IsValid)
            {
                string[] date = PromoDateString.PersianToEnglish().Split('/');
                c.PromoDate = new PersianDateTime(Convert.ToInt32(date[0]), Convert.ToInt32(date[1]), Convert.ToInt32(date[2])).ToDateTime();

                db.Config.Update(c);
                try
                {
                    await db.SaveChangesAsync();
                    msg = "عملیات موفقیت آمیز بود.";
                    status = "success";
                }
                catch (DbUpdateException e)
                {
                    msg = "عملیات با خطا مواجه شد. جزئیات: " + e.Message;
                    status = "danger";
                }
            }
            else
            {
                msg = "عملیات با خطا مواجه شد. جزئیات: خطای اعتبار سنجی فرم رخ داده است؛ لطفا فرم را بررسی کنید.";
                status = "danger";
            }
            return Json(new { msg, status });
        }

        [HttpPost]
        public async Task<IActionResult> UploadMultimedia(string type, IFormFile file)
        {
            string path = "";
            if (type == "audioExample")
            {
                path = Path.Combine(_environment.WebRootPath, "audio\\audio-example.mp3");
            }
            try
            {
                using (var stream = new FileStream(path, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }
                TempData["msg"] = "فایل با موفقیت جایگزین شد. |success";
            }
            catch (Exception)
            {
                TempData["msg"] = "خطا در جایگزینی فایل. احتمال دارد فایل در حال استفاده باشد یا مجوز دسترسی در سرور صادر نشده باشد. |danger";
            }
            return Redirect(Request.Headers["Referer"].ToString());
        }

        [HttpGet]
        public async Task<IActionResult> Blog(int? pageNumber)
        {
            var data = db.Blog.OrderByDescending(a => a.Date);
            var pageNum = pageNumber ?? 1;
            var onePageOfData = await data.ToPagedListAsync(pageNum, 10);
            ViewBag.data = onePageOfData;
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> CreateBlog()
        {
            ViewData["tags"] = await db.Tag.Where(a => a.Type.Equals((byte)TagType.Blog)).AsNoTracking().ToListAsync();
            return View("~/Views/Admin/Create/Blog.cshtml");
        }

        [HttpPost]
        public async Task<IActionResult> CreateBlog(Blog b, string rawDate, int[] tags, IFormFile picture)
        {
            if (ModelState.IsValid)
            {
                if (picture != null)
                {
                    if (picture.Length <= 512000)
                    {
                        if (picture.ContentType == "image/jpeg" || picture.ContentType == "image/png")
                        {
                            var fileName = Path.GetRandomFileName() + Path.GetExtension(picture.FileName).ToLower();
                            var path = Path.Combine(_environment.WebRootPath, "img\\blog", fileName);
                            using (var stream = new FileStream(path, FileMode.Create))
                            {
                                await picture.CopyToAsync(stream);
                            }

                            using (Image img = Image.FromStream(picture.OpenReadStream()))
                            {
                                var x = img.Resize(375, 250, true);
                                var pathSm = Path.Combine(_environment.WebRootPath, "img\\blog", "md-" + fileName);
                                x.Save(pathSm);
                            }

                            using (Image img = Image.FromStream(picture.OpenReadStream()))
                            {
                                var x = img.Resize(90, 60, true);
                                var pathSm = Path.Combine(_environment.WebRootPath, "img\\blog", "sm-" + fileName);
                                x.Save(pathSm);
                            }

                            b.Image = fileName;

                            var dateTime = rawDate.Split(' ');
                            var date = dateTime[0];
                            var time = dateTime[1];
                            var Date = date.PersianToEnglish().Split('/');
                            var Time = time.PersianToEnglish().Split(':');
                            b.Date = new PersianDateTime(Convert.ToInt32(Date[0]), Convert.ToInt32(Date[1]), Convert.ToInt32(Date[2]), Convert.ToInt32(Time[0]), Convert.ToInt32(Time[1]), Convert.ToInt32(Time[2])).ToDateTime();
                            b.ViewCount = 0;
                            b.ApplicationUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                            db.Blog.Add(b);
                            try
                            {
                                await db.SaveChangesAsync();

                                string shortLink = _linkTools.GenerateShortLink(5, ShortLinkType.Blog);
                                db.ShortLink.Add(new ShortLink
                                {
                                    ItemId = b.Id,
                                    ShortKey = shortLink,
                                    Type = (int)ShortLinkType.Blog
                                });

                                if (tags.Length > 0)
                                {
                                    foreach (var item in tags)
                                    {
                                        db.Add(new BlogTag
                                        {
                                            BlogId = b.Id,
                                            TagId = item
                                        });
                                    }
                                }

                                await db.SaveChangesAsync();

                                TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                            }
                            catch (Exception e)
                            {
                                TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                            }
                        }
                        else
                        {
                            TempData["msg"] = "لطفا از فرمت jpg  یا png استفاده کنید |danger";
                        }
                    }
                    else
                    {
                        TempData["msg"] = "حجم تصویر بیشتر از 512 کیلوبایت است |danger";
                    }
                }
                else
                {
                    TempData["msg"] = "لطفا یک تصویر انتخاب کنید. |danger";
                }
            }
            else
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. لطفا مقادیر فرم را بررسی و دوباره ارسال کنید. |danger";
            }
            return RedirectToAction("Blog");
        }

        [HttpGet]
        public async Task<IActionResult> EditBlog(int? id)
        {
            if (!id.HasValue)
            {
                return NotFound();
            }
            var item = await db.Blog.FindAsync(id.Value);
            var currentTags = await db.BlogTag.AsNoTracking().Where(a => a.BlogId.Equals(id.Value)).Select(a => a.TagId).ToListAsync();
            ViewData["currentTags"] = await db.Tag.AsNoTracking().Where(a => currentTags.Contains(a.Id)).Select(a => a.Id).ToListAsync();
            ViewData["tags"] = await db.Tag.Where(a => a.Type.Equals((byte)TagType.Blog)).AsNoTracking().ToListAsync();
            return View("~/Views/Admin/Edit/Blog.cshtml", item);
        }

        [HttpPost]
        public async Task<IActionResult> EditBlog(Blog b, string rawDate, int[] tags, IFormFile picture)
        {
            if (ModelState.IsValid)
            {
                if (!string.IsNullOrWhiteSpace(rawDate))
                {
                    var dateTime = rawDate.Split(' ');
                    var date = dateTime[0];
                    var time = dateTime[1];
                    var Date = date.PersianToEnglish().Split('/');
                    var Time = time.PersianToEnglish().Split(':');
                    b.Date = new PersianDateTime(Convert.ToInt32(Date[0]), Convert.ToInt32(Date[1]), Convert.ToInt32(Date[2]), Convert.ToInt32(Time[0]), Convert.ToInt32(Time[1]), Convert.ToInt32(Time[2])).ToDateTime();
                }

                var currentTags = await db.BlogTag.Where(a => a.BlogId.Equals(b.Id)).ToListAsync();
                if (currentTags.Count > 0)
                {
                    db.BlogTag.RemoveRange(currentTags.AsEnumerable());
                }
                if (tags.Length > 0)
                {
                    foreach (var item in tags)
                    {
                        db.Add(new BlogTag
                        {
                            BlogId = b.Id,
                            TagId = item
                        });
                    }
                }
                if (picture != null)
                {
                    if (picture.Length <= 512000)
                    {
                        if (picture.ContentType == "image/jpeg" || picture.ContentType == "image/png")
                        {
                            var oldPic = Path.Combine(_environment.WebRootPath, "img\\blog", b.Image);

                            string name = Path.GetRandomFileName();
                            string ext = Path.GetExtension(picture.FileName).ToLower();
                            var fileName = name + ext;
                            var path = Path.Combine(_environment.WebRootPath, "img\\blog", fileName);
                            using (var stream = new FileStream(path, FileMode.Create))
                            {
                                await picture.CopyToAsync(stream);
                            }

                            using (Image img = Image.FromStream(picture.OpenReadStream()))
                            {
                                var x = img.Resize(375, 250, true);
                                var pathSm = Path.Combine(_environment.WebRootPath, "img\\blog", "md-" + fileName);
                                x.Save(pathSm);
                            }

                            using (Image img = Image.FromStream(picture.OpenReadStream()))
                            {
                                var x = img.Resize(90, 60, true);
                                var pathSm = Path.Combine(_environment.WebRootPath, "img\\blog", "sm-" + fileName);
                                x.Save(pathSm);
                            }

                            b.Image = fileName;
                            db.Update(b);
                            try
                            {
                                await db.SaveChangesAsync();
                                if (System.IO.File.Exists(oldPic))
                                {
                                    try
                                    {
                                        System.IO.File.Delete(oldPic);
                                    }
                                    catch (Exception e)
                                    {
                                        TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                                        return RedirectToAction("Blog");
                                    }
                                }
                                TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                            }
                            catch (Exception e)
                            {
                                TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                            }
                        }
                        else
                        {
                            TempData["msg"] = "لطفا از فرمت jpg  یا png استفاده کنید |danger";
                        }
                    }
                    else
                    {
                        TempData["msg"] = "حجم تصویر بیشتر از 512 کیلوبایت است |danger";
                    }
                }
                else
                {
                    db.Update(b);
                    try
                    {
                        await db.SaveChangesAsync();
                        TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                    }
                    catch (Exception e)
                    {
                        TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                    }
                }
            }
            else
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. لطفا مقادیر فرم را بررسی و دوباره ارسال کنید. |danger";
            }
            return RedirectToAction("Blog");
        }

        [HttpPost]
        public async Task<IActionResult> DeleteBlog(int id)
        {
            var i = await db.Blog.FindAsync(id);
            if (i != null)
            {
                var path = Path.Combine(_environment.WebRootPath, "img\\blog", i.Image);
                var pathMd = Path.Combine(_environment.WebRootPath, "img\\blog", "md-" + i.Image);
                var pathSm = Path.Combine(_environment.WebRootPath, "img\\blog", "sm-" + i.Image);

                db.Blog.Remove(i);
                try
                {
                    System.IO.File.Delete(path);
                    System.IO.File.Delete(pathMd);
                    System.IO.File.Delete(pathSm);

                    await db.SaveChangesAsync();
                    TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                }
                catch (Exception e)
                {
                    TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                }
            }
            return Redirect(Request.Headers["Referer"].ToString());
        }

        [HttpGet]
        public async Task<IActionResult> Slider()
        {
            return View(await db.MainSlider.AsNoTracking().OrderBy(a => a.Sort).ToListAsync());
        }

        [HttpPost]
        public async Task<IActionResult> Slider(MainSlider m, IFormFile picture)
        {
            if (ModelState.IsValid)
            {
                if (picture != null)
                {
                    if (picture.Length <= 512000)
                    {
                        if (picture.ContentType == "image/jpeg" || picture.ContentType == "image/png" || picture.ContentType == "image/webp")
                        {
                            var fileName = Path.GetRandomFileName() + Path.GetExtension(picture.FileName).ToLower();
                            var path = Path.Combine(_environment.WebRootPath, "img\\slider", fileName);
                            using (var stream = new FileStream(path, FileMode.Create))
                            {
                                await picture.CopyToAsync(stream);
                            }
                            try
                            {
                                m.Image = fileName;
                                m.Date = DateTime.Now;
                                if (!m.Expire.HasValue)
                                {
                                    m.Expire = 9999;
                                }
                                db.MainSlider.Add(m);
                                await db.SaveChangesAsync();
                                TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                            }
                            catch (Exception e)
                            {
                                TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                            }
                        }
                        else
                        {
                            TempData["msg"] = "لطفا یک فایل با پسوند jpg یا png انتخاب کنید |danger";
                        }
                    }
                    else
                    {
                        TempData["msg"] = "آخرین حجم مجاز برای این تصویر 512 کیلوبایت است |danger";
                    }
                }
                else
                {
                    TempData["msg"] = "لطفا یک تصویر انتخاب کنید |danger";
                }
            }
            else
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. لطفا مقادیر فرم را بررسی و دوباره ارسال کنید. |danger";
            }
            return RedirectToAction("Slider");
        }

        [HttpPost]
        public JsonResult EditSlider(MainSlider m, int? newExpire)
        {
            string msg;
            string stat;
            string newpd = "";
            if (ModelState.IsValid)
            {
                if (newExpire.HasValue)
                {
                    m.Expire = newExpire.Value;
                    m.Date = DateTime.Now;
                    newpd = new PersianDateTime(m.Date.AddDays(newExpire.Value)).ToString("yyyy/MM/dd");
                }
                db.Update(m);
                try
                {
                    db.SaveChanges();
                    msg = "تغییرات با موفقیت ذخیره شد";
                    stat = "success";
                }
                catch (DbUpdateException e)
                {
                    msg = "خطا در ذخیره اطلاعات و برقراری ارتباط با پایگاه داده رخ داده است. لطفا مجدد تلاش کنید. جزئیات: " + e.Message;
                    stat = "danger";
                }
                catch (Exception e)
                {
                    msg = e.Message;
                    stat = "danger";
                }
            }
            else
            {
                msg = "خطا در اعتبار سنجی فرم وجود دارد. لطفا فرم را بررسی و سپس تلاش کنید.";
                stat = "danger";
            }
            return Json(new { message = msg, status = stat, newpd });
        }

        public JsonResult RemoveSlide(int id)
        {
            string msg;
            string stat;
            var i = db.MainSlider.Find(id);
            if (i != null)
            {
                db.MainSlider.Remove(i);
                try
                {
                    db.SaveChanges();
                    msg = "عملیات حذف موفقیت آمیز بود.";
                    stat = "success";
                }
                catch (DbUpdateException e)
                {
                    msg = "خطا در ذخیره اطلاعات و برقراری ارتباط با پایگاه داده رخ داده است. لطفا مجدد تلاش کنید. جزئیات: " + e.Message;
                    stat = "danger";
                }
                catch (Exception e)
                {
                    msg = e.Message;
                    stat = "danger";
                }
                //deleting from disk
                var path = Path.Combine(_environment.WebRootPath, "img\\slider", i.Image);
                FileInfo fi = new FileInfo(path);
                try
                {
                    fi.Delete();
                }
                catch (IOException e)
                {
                    msg = e.Message;
                    stat = "danger";
                }
            }
            else
            {
                msg = "مورد درخواستی یافت نشد";
                stat = "danger";
            }
            return Json(new { message = msg, status = stat });
        }

        [HttpPost]
        public JsonResult EditSliderImage(IFormFile image, int id)
        {
            string stat;
            string msg;
            if (image != null)
            {
                if (image.Length <= 512000)
                {
                    if (image.ContentType == "image/jpeg" || image.ContentType == "image/png" || image.ContentType == "image/webp")
                    {
                        var path = Path.Combine(_environment.WebRootPath, "img\\slider");
                        var i = db.MainSlider.Find(id);
                        if (System.IO.File.Exists(path + i.Image))
                        {
                            try
                            {
                                System.IO.File.Delete(path + i.Image);
                            }
                            catch (IOException e)
                            {
                                msg = "خطا! فایل تصویری در حال استفاده در یک پردازش دیگر است. لطفا دوباره امتحان کنید. جزئیات: " + e.Message;
                                stat = "uk-alert-danger";
                                return Json(new { message = msg, status = stat });
                            }
                        }

                        var fileName = Path.GetRandomFileName() + Path.GetExtension(image.FileName).ToLower();
                        var P = Path.Combine(_environment.WebRootPath, "img\\slider", fileName);
                        using (var stream = new FileStream(P, FileMode.Create))
                        {
                            image.CopyTo(stream);
                        }
                        try
                        {
                            i.Image = fileName;
                            db.Update(i);
                            db.SaveChanges();
                            msg = "تصویر با موفقیت آپلود و جایگزین شد";
                            stat = "success";
                        }
                        catch (NotImplementedException notImp)
                        {
                            msg = notImp.Message;
                            stat = "danger";
                        }
                    }
                    else
                    {
                        msg = "لطفا از فرمت jpg  یا png استفاده کنید";
                        stat = "danger";
                    }
                }
                else
                {
                    msg = "حجم تصویر بیشتر از 512 کیلوبایت است";
                    stat = "danger";
                }
            }
            else
            {
                msg = "لطفا یک تصویر انتخاب کنید.";
                stat = "danger";
            }
            return Json(new
            {
                message = msg,
                status = stat
            });
        }

        [HttpGet]
        public async Task<IActionResult> Contact(int? pageNumber)
        {
            var data = db.ContactUs.AsNoTracking().OrderByDescending(a => a.CreateDate);
            var pageNum = pageNumber ?? 1;
            var onePageOfData = await data.ToPagedListAsync(pageNum, 10);
            ViewBag.data = onePageOfData;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ContactDetail(int id)
        {
            var item = await db.ContactUs.FindAsync(id);
            if (!item.IsRead)
            {
                item.IsRead = true;
                db.Update(item);
                await db.SaveChangesAsync();
            }
            return PartialView("_ContactDetail", item);
        }

        [HttpPost]
        public async Task<IActionResult> DeleteContactMessage(int id)
        {
            var i = await db.ContactUs.FindAsync(id);
            if (i != null)
            {
                db.ContactUs.Remove(i);
                try
                {
                    await db.SaveChangesAsync();
                    TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                }
                catch (Exception e)
                {
                    TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                }
            }
            return Redirect(Request.Headers["Referer"].ToString());
        }

        [HttpGet]
        public async Task<IActionResult> Tag(int? pageNumber)
        {
            var data = db.Tag.AsNoTracking();
            var pageNum = pageNumber ?? 1;
            var onePageOfData = await data.OrderByDescending(a => a.Id).ToPagedListAsync(pageNum, 10);
            ViewBag.data = onePageOfData;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Tag(Tag t, IFormFile img)
        {
            if (ModelState.IsValid)
            {
                if (await db.Tag.AnyAsync(a => a.UniqueName.Equals(t.UniqueName)))
                {
                    TempData["msg"] = "این عنوان مسیر از قبل ثبت شده است. لطفا قبل از ارسال با استفاده ار دکمه قرمز رنگ بررسی نمایید. |danger";
                    return RedirectToAction("Tag");
                }

                if (img != null)
                {
                    if (img.Length <= 512000)
                    {
                        var validTypes = new string[] { "image/jpeg", "image/png", "image/webp" };
                        if (!validTypes.Contains(img.ContentType))
                        {
                            TempData["msg"] = "فرمت فایل ارسالی مجاز نیست. |danger";
                            return Redirect(Request.Headers["Referer"].ToString());
                        }

                        if (!Directory.Exists(Path.Combine(_environment.WebRootPath, "img\\tag")))
                        {
                            Directory.CreateDirectory(Path.Combine(_environment.WebRootPath, "img\\tag"));
                        }

                        var fileName = Path.GetRandomFileName() + Path.GetExtension(img.FileName).ToLower();
                        var path = Path.Combine(_environment.WebRootPath, "img\\tag", fileName);
                        using (var stream = new FileStream(path, FileMode.Create))
                        {
                            await img.CopyToAsync(stream);
                        }

                        t.Picture = fileName;
                        db.Add(t);
                        try
                        {
                            await db.SaveChangesAsync();
                            TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                        }
                        catch (DbUpdateException e)
                        {
                            TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                        }
                    }
                    else
                    {
                        TempData["msg"] = "حجم تصویر بیشتر از 512 کیلوبایت است |danger";
                    }
                }
                else
                {
                    TempData["msg"] = "لطفا یک تصویر انتخاب کنید. |danger";
                }
            }
            else
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. جزئیات: خطای اعتبار سنجی فرم رخ داده است؛ لطفا فرم را بررسی کنید. |danger";
            }
            return RedirectToAction("Tag");
        }

        [HttpPost]
        public JsonResult TagDuplicate(string value)
        {
            string msg = "";
            string status = "";
            if (string.IsNullOrWhiteSpace(value))
            {
                msg = "لطفا عنوان مسیر را تایپ نمائید.";
                status = "danger";
            }
            else
            {
                int c = db.Tag.AsNoTracking().Where(a => a.UniqueName.Equals(value)).Count();
                if (c > 0)
                {
                    msg = "این عنوان مسیر از قبل ثبت شده است.";
                    status = "danger";
                }
                else
                {
                    msg = "این عنوان مسیر از قبل ثبت نشده است و می توانید آن را ثبت نمائید.";
                    status = "success";
                }
            }
            return Json(new { msg, status });
        }

        [HttpGet]
        public async Task<PartialViewResult> EditTag(int id)
        {
            return PartialView("~/Views/Admin/Edit/Tag.cshtml", await db.Tag.AsNoTracking().SingleOrDefaultAsync(a => a.Id.Equals(id)));
        }

        [HttpPost]
        public async Task<IActionResult> EditTag(Tag t, IFormFile img)
        {
            if (ModelState.IsValid)
            {
                if (await db.Tag.AnyAsync(a => a.UniqueName.Equals(t.UniqueName) && a.Id != t.Id))
                {
                    TempData["msg"] = "این عنوان مسیر از قبل ثبت شده است. لطفا قبل از ارسال با استفاده ار دکمه قرمز رنگ بررسی نمایید. |danger";
                    return RedirectToAction("Tag");
                }

                var tag = await db.Tag.FindAsync(t.Id);
                tag.Name = t.Name;
                tag.UniqueName = t.UniqueName;

                if (img != null)
                {
                    if (img.Length <= 512000)
                    {
                        var validTypes = new string[] { "image/jpeg", "image/png", "image/webp" };
                        if (!validTypes.Contains(img.ContentType))
                        {
                            TempData["msg"] = "فرمت فایل ارسالی مجاز نیست. |danger";
                            return Redirect(Request.Headers["Referer"].ToString());
                        }

                        if (!Directory.Exists(Path.Combine(_environment.WebRootPath, "img\\tag")))
                        {
                            Directory.CreateDirectory(Path.Combine(_environment.WebRootPath, "img\\tag"));
                        }
                        if (!string.IsNullOrEmpty(tag.Picture))
                        {
                            if (System.IO.File.Exists(Path.Combine(_environment.WebRootPath, "img\\tag", tag.Picture)))
                            {
                                try
                                {
                                    System.IO.File.Delete(Path.Combine(_environment.WebRootPath, "img\\tag", tag.Picture));
                                }
                                catch (Exception e)
                                {
                                    TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                                    return Redirect(Request.Headers["Referer"].ToString());
                                }
                            }
                        }

                        var fileName = Path.GetRandomFileName() + Path.GetExtension(img.FileName).ToLower();
                        var path = Path.Combine(_environment.WebRootPath, "img\\tag", fileName);

                        using (var stream = new FileStream(path, FileMode.Create))
                        {
                            await img.CopyToAsync(stream);
                        }

                        tag.Picture = fileName;
                    }
                    else
                    {
                        TempData["msg"] = "حجم تصویر بیشتر از 512 کیلوبایت است |danger";
                        return RedirectToAction("Tag");
                    }
                }

                db.Update(tag);
                try
                {
                    await db.SaveChangesAsync();
                    TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                }
                catch (DbUpdateException e)
                {
                    TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                }
            }
            else
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. جزئیات: خطای اعتبار سنجی فرم رخ داده است؛ لطفا فرم را بررسی کنید. |danger";
            }
            return RedirectToAction("Tag");
        }

        [HttpPost]
        public IActionResult DeleteTag(int id)
        {
            var t = db.Tag.Find(id);
            db.Tag.Remove(t);
            try
            {
                db.SaveChanges();
                TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
            }
            catch (DbUpdateException e)
            {
                TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
            }
            return RedirectToAction("Tag");
        }

        [HttpGet]
        public async Task<IActionResult> Gallery(int? pageNumber)
        {
            var data = db.UploadedFiles.AsNoTracking().OrderByDescending(a => a.Id);
            var pageNum = pageNumber ?? 1;
            var onePageOfData = await data.ToPagedListAsync(pageNum, 24);
            ViewBag.data = onePageOfData;
            return View();
        }

        [HttpPost]
        public async Task<JsonResult> Gallery(List<IFormFile> images)
        {
            if (images == null)
            {
                return Json(false);
            }
            var validTypes = new string[] { "image/jpeg", "image/png", "image/gif", "image/webp" };
            foreach (var img in images)
            {
                if (validTypes.Contains(img.ContentType))
                {
                    if (!Directory.Exists(Path.Combine(_environment.WebRootPath, "img\\upload")))
                    {
                        Directory.CreateDirectory(Path.Combine(_environment.WebRootPath, "img\\upload"));
                    }

                    string name = Path.GetRandomFileName();
                    string ext = Path.GetExtension(img.FileName).ToLower();
                    var fileName = name + ext;
                    var path = Path.Combine(_environment.WebRootPath, "img\\upload", fileName);
                    using (var stream = new FileStream(path, FileMode.Create))
                    {
                        await img.CopyToAsync(stream);
                    }
                    var up = new UploadedFiles
                    {
                        Name = name,
                        Type = ext
                    };
                    await db.UploadedFiles.AddAsync(up);
                }
                else
                {
                    TempData["msg"] = $"فرمت فایل {img.FileName} مجاز نیست. |danger";
                }
            }
            try
            {
                await db.SaveChangesAsync();
            }
            catch (Exception e)
            {
                TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                return Json(false);
            }
            return Json(true);
        }

        [HttpPost]
        public JsonResult DeleteUploadedFile(int id)
        {
            var up = db.UploadedFiles.Find(id);
            string msg;
            string status;
            if (up != null)
            {
                string path = Path.Combine(_environment.WebRootPath, "img\\upload", up.Name + "" + up.Type);
                if (System.IO.File.Exists(path))
                {
                    try
                    {
                        System.IO.File.Delete(path);
                    }
                    catch (Exception e)
                    {
                        msg = e.Message;
                        status = "danger";
                        return Json(new { msg, status });
                    }
                }
                db.UploadedFiles.Remove(up);
                try
                {
                    db.SaveChanges();
                    msg = "تصویر با موفقیت حذف شد.";
                    status = "success";
                }
                catch (Exception e)
                {
                    msg = e.Message;
                    status = "danger";
                }
            }
            else
            {
                msg = "تصویر پیدا نشد!";
                status = "danger";
            }
            return Json(new { msg, status });
        }

        [HttpPost]
        public ActionResult ResizeImage(IFormFile img, int? width, int? height, bool? force, bool? isDownload)
        {
            if (img == null || !width.HasValue || !height.HasValue || !force.HasValue || !isDownload.HasValue)
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. لطفا مقادیر فرم را بررسی و دوباره ارسال کنید. |danger";
                return Redirect(Request.Headers["Referer"].ToString());
            }
            using (Image i = Image.FromStream(img.OpenReadStream()))
            {
                string format = img.ContentType;
                if (isDownload.Value)
                    return File(i.Resize(width.Value, height.Value, force.Value).ToByteArray(format), format, "resized-" + img.FileName);
                else
                    return File(i.Resize(width.Value, height.Value, force.Value).ToByteArray(format), format);
            }
        }

        [HttpGet]
        public async Task<IActionResult> PaymentPortal()
        {
            return View(await db.PaymentPortal.OrderBy(a => a.Title).ToListAsync());
        }

        [HttpPost]
        public async Task<IActionResult> PaymentPortal(PaymentPortal p, IFormFile img)
        {
            if (ModelState.IsValid)
            {
                if (img != null)
                {
                    var validTypes = new string[] { "image/jpeg", "image/png", "image/webp" };
                    if (!validTypes.Contains(img.ContentType))
                    {
                        TempData["msg"] = "فرمت فایل ارسالی مجاز نیست. |danger";
                        return Redirect(Request.Headers["Referer"].ToString());
                    }

                    if (!Directory.Exists(Path.Combine(_environment.WebRootPath, "img\\portal")))
                    {
                        Directory.CreateDirectory(Path.Combine(_environment.WebRootPath, "img\\portal"));
                    }

                    string name = Path.GetRandomFileName();
                    string ext = Path.GetExtension(img.FileName).ToLower();
                    var fileName = name + ext;
                    var path = Path.Combine(_environment.WebRootPath, "img\\portal", fileName);

                    using (var stream = new FileStream(path, FileMode.Create))
                    {
                        await img.CopyToAsync(stream);
                    }
                    p.Picture = fileName;
                }
                db.Add(p);
                try
                {
                    await db.SaveChangesAsync();
                    TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                }
                catch (Exception e)
                {
                    TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                }
            }
            else
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. لطفا مقادیر فرم را بررسی و دوباره ارسال کنید. |danger";
            }
            return RedirectToAction("PaymentPortal");
        }

        [HttpPost]
        public async Task<IActionResult> PaymentPortalDetail(int id)
        {
            return PartialView("~/Views/Admin/Edit/PaymentPortal.cshtml", await db.PaymentPortal.AsNoTracking().SingleAsync(a => a.Id.Equals(id)));
        }

        [HttpPost]
        public async Task<IActionResult> EditPaymentPortal(PaymentPortal p, IFormFile img)
        {
            if (ModelState.IsValid)
            {
                var activeProtalCount = await db.PaymentPortal.Where(a => a.Status).CountAsync();

                var i = await db.PaymentPortal.FindAsync(p.Id);

                if (i.Status && !p.Status && activeProtalCount == 1)
                {
                    TempData["msg"] = "عملیات امکان پذیز نمی باشد. باید یک درگاه فعال در فروشگاه داشته باشید. |danger";
                    return Redirect(Request.Headers["Referer"].ToString());
                }

                i.Status = p.Status;
                i.Title = p.Title;
                if (img != null)
                {
                    var validTypes = new string[] { "image/jpeg", "image/png", "image/webp" };
                    if (!validTypes.Contains(img.ContentType))
                    {
                        TempData["msg"] = "فرمت فایل ارسالی مجاز نیست. |danger";
                        return Redirect(Request.Headers["Referer"].ToString());
                    }

                    if (!Directory.Exists(Path.Combine(_environment.WebRootPath, "img\\portal")))
                    {
                        Directory.CreateDirectory(Path.Combine(_environment.WebRootPath, "img\\portal"));
                    }
                    if (!string.IsNullOrEmpty(i.Picture))
                    {
                        if (System.IO.File.Exists(Path.Combine(_environment.WebRootPath, "img\\portal", i.Picture)))
                        {
                            try
                            {
                                System.IO.File.Delete(Path.Combine(_environment.WebRootPath, "img\\portal", i.Picture));
                            }
                            catch (Exception e)
                            {
                                TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                                return Redirect(Request.Headers["Referer"].ToString());
                            }
                        }
                    }
                    string name = Path.GetRandomFileName();
                    string ext = Path.GetExtension(img.FileName).ToLower();
                    var fileName = name + ext;
                    var path = Path.Combine(_environment.WebRootPath, "img\\portal", fileName);

                    using (var stream = new FileStream(path, FileMode.Create))
                    {
                        await img.CopyToAsync(stream);
                    }
                    i.Picture = fileName;
                }
                db.Update(i);
                try
                {
                    await db.SaveChangesAsync();
                    TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                }
                catch (Exception e)
                {
                    TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                }
            }
            else
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. لطفا مقادیر فرم را بررسی و دوباره ارسال کنید. |danger";
            }
            return RedirectToAction("PaymentPortal");
        }

        [HttpPost]
        public async Task<ActionResult> UserLock(string id, string note)
        {
            if (!string.IsNullOrEmpty(id))
            {
                var user = await _userManager.FindByIdAsync(id);
                if (user != null)
                {
                    if (!string.IsNullOrWhiteSpace(note))
                    {
                        user.LockoutReason = note;
                        var updateResult = await _userManager.UpdateAsync(user);
                        if (!updateResult.Succeeded)
                        {
                            TempData["msg"] = "عملیات با خطا مواجه شد. (update note) |danger";
                            return Redirect(Request.Headers["Referer"].ToString());
                        }
                    }
                    await _userManager.SetLockoutEnabledAsync(user, true);
                    var result = await _userManager.SetLockoutEndDateAsync(user, DateTime.Now.AddYears(10));
                    if (result.Succeeded)
                    {
                        TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                    }
                    else
                    {
                        TempData["msg"] = "عملیات با خطا مواجه شد. |danger";
                    }
                }
                else
                {
                    TempData["msg"] = "کاربر پیدا نشد. |danger";
                }
            }
            else
            {
                TempData["msg"] = "درخواست غیر مجاز. |danger";
            }
            return Redirect(Request.Headers["Referer"].ToString());
        }

        [HttpPost]
        public async Task<ActionResult> UserUnlock(string id)
        {
            if (!string.IsNullOrEmpty(id))
            {
                var user = await _userManager.FindByIdAsync(id);
                if (user != null)
                {
                    user.LockoutReason = "";
                    var updateResult = await _userManager.UpdateAsync(user);
                    if (!updateResult.Succeeded)
                    {
                        TempData["msg"] = "عملیات با خطا مواجه شد. (update note) |danger";
                        return Redirect(Request.Headers["Referer"].ToString());
                    }
                    var result = await _userManager.SetLockoutEndDateAsync(user, null);
                    if (result.Succeeded)
                    {
                        TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                    }
                    else
                    {
                        TempData["msg"] = "عملیات با خطا مواجه شد. |danger";
                    }
                }
                else
                {
                    TempData["msg"] = "کاربر پیدا نشد. |danger";
                }
            }
            else
            {
                TempData["msg"] = "درخواست غیر مجاز. |danger";
            }
            return Redirect(Request.Headers["Referer"].ToString());
        }

        [HttpPost]
        public async Task<JsonResult> EditUserRole(string userId, string roleName, bool Value)
        {
            var appUser = await _userManager.FindByIdAsync(userId);
            if (Value)
            {
                var result = await _userManager.AddToRoleAsync(appUser, roleName);
                if (result.Succeeded)
                    return Json(true);
                else
                    return Json(false);

            }
            else
            {
                var result = await _userManager.RemoveFromRoleAsync(appUser, roleName);
                if (result.Succeeded)
                    return Json(true);
                else
                    return Json(false);
            }
        }

        public async Task<IActionResult> Users(int? p)
        {
            var data = _userManager.Users;
            var pageNumber = p ?? 1;
            var onePageOfData = await data.OrderByDescending(a => a.RegisterDate).ToPagedListAsync(pageNumber, 10);
            ViewBag.data = onePageOfData;
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> EditUser(string id)
        {
            var user = await _userManager.FindByIdAsync(id);

            ViewData["userRoles"] = await _userManager.GetRolesAsync(user);
            ViewData["roles"] = await _roleManager.Roles.OrderBy(a => a.Name).ToListAsync();

            return View("~/Views/Admin/Edit/User.cshtml", new EditUserVM
            {
                Avatar = user.Avatar,
                Birth = user.Birth,
                Email = user.Email,
                EmailConfirmed = user.EmailConfirmed,
                Firstname = user.Firstname,
                Id = user.Id,
                Lastname = user.Lastname,
                LockoutEnabled = user.LockoutEnabled,
                LockoutEnd = user.LockoutEnd,
                NationalId = user.NationalId,
                PhoneNumber = user.PhoneNumber,
                PhoneNumberConfirmed = user.PhoneNumberConfirmed,
                Tel = user.Tel
            });
        }

        [HttpPost]
        public async Task<IActionResult> EditUser(EditUserVM u, IFormFile pic)
        {
            if (ModelState.IsValid)
            {
                u.NationalId = u.NationalId.PersianToEnglish();
                if (!u.NationalId.isNumber())
                {
                    TempData["msg"] = "کد ملی وارد شده باید یک عدد باشد |danger";
                    return Redirect(Request.Headers["Referer"].ToString());
                }
                if (await _userManager.Users.AnyAsync(a => a.NationalId.Equals(u.NationalId) && !a.Id.Equals(u.Id)))
                {
                    TempData["msg"] = "کد ملی وارد شده در سیستم وجود دارد |danger";
                    return Redirect(Request.Headers["Referer"].ToString());
                }

                u.PhoneNumber = u.PhoneNumber.PersianToEnglish();
                if (!u.PhoneNumber.isNumber())
                {
                    TempData["msg"] = "شماره تلفن همراه وارد شده باید یک عدد باشد |danger";
                    return Redirect(Request.Headers["Referer"].ToString());
                }
                if (await _userManager.Users.AnyAsync(a => a.PhoneNumber.Equals(u.PhoneNumber) && !a.Id.Equals(u.Id)))
                {
                    TempData["msg"] = "شماره تلفن همراه وارد شده در سیستم ثبت شده است. |danger";
                    return Redirect(Request.Headers["Referer"].ToString());
                }

                var user = await _userManager.FindByIdAsync(u.Id);

                string[] b = u.BirthString.PersianToEnglish().Split('/');
                user.Birth = new PersianDateTime(Convert.ToInt32(b[0]), Convert.ToInt32(b[1]), Convert.ToInt32(b[2])).ToDateTime();
                user.Firstname = u.Firstname;
                user.Lastname = u.Lastname;
                user.Email = u.Email;
                user.EmailConfirmed = u.EmailConfirmed;
                user.NationalId = u.NationalId;
                user.Tel = u.Tel;
                user.PhoneNumber = u.PhoneNumber;
                user.PhoneNumberConfirmed = u.PhoneNumberConfirmed;

                var validTypes = new string[] { "image/jpeg", "image/png" };
                if (pic != null)
                {
                    if (validTypes.Contains(pic.ContentType))
                    {
                        var fileName = Path.GetRandomFileName() + Path.GetExtension(pic.FileName).ToLower();
                        using (var stream = new FileStream(Path.Combine(_environment.WebRootPath, "img\\user", fileName), FileMode.Create))
                        {
                            await pic.CopyToAsync(stream);
                        }
                        if (!string.IsNullOrEmpty(user.Avatar))
                        {
                            try
                            {
                                System.IO.File.Delete(Path.Combine(_environment.WebRootPath, "img\\user", user.Avatar));
                            }
                            catch (Exception e)
                            {
                                TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                                return Redirect(Request.Headers["Referer"].ToString());
                            }
                        }
                        user.Avatar = fileName;
                    }
                    else
                    {
                        TempData["msg"] = $"فرمت فایل های ارسالی مجاز نیست. باید png یا jpg ارسال شود. |danger";
                        return Redirect(Request.Headers["Referer"].ToString());
                    }
                }

                var update = await _userManager.UpdateAsync(user);
                if (update.Succeeded)
                {
                    TempData["msg"] = "عملیات موفقیت آمیز بود |success";
                    return RedirectToAction("Users");
                }
                else
                {
                    string error = "";
                    foreach (var item in update.Errors)
                    {
                        if (item.Equals(update.Errors.Last()))
                        {
                            error = error + item.Code + " " + item.Description;
                        }
                        else
                        {
                            error = error + item.Code + " " + item.Description + " | ";
                        }
                    }
                    TempData["msg"] = $"خطا در ذخیره اطلاعات و برقراری ارتباط با پایگاه داده رخ داده است. لطفا مجدد تلاش کنید. جزئیات: {error} |danger";
                }
            }
            else
            {
                TempData["msg"] = "خطای اعتبار سنجی رخ داده است. لطفا فرم را بررسی کنید |danger";
            }
            return Redirect(Request.Headers["Referer"].ToString());
        }

        public async Task<IActionResult> Product(int? p)
        {
            var pageNumber = p ?? 1;
            var onePageOfData = await db.Product.OrderByDescending(a => a.Id).ToPagedListAsync(pageNumber, 15);
            ViewBag.data = onePageOfData;
            return View();
        }

        [HttpPost]
        public async Task<JsonResult> GetAllTags()
        {
            return Json(await db.Tag.Where(a => a.Type.Equals((byte)TagType.Product)).Select(a => new { a.Id, a.Name }).ToListAsync());
        }

        [HttpPost]
        public async Task<IActionResult> Product(string filterBy, string param, int? param1, int? param2, int? pageNumber)
        {
            var data = db.Product.AsQueryable();
            switch (filterBy)
            {
                case "name":
                    data = data.Where(a => a.Title.Contains(param));
                    break;
                case "code":
                    param = param.PersianToEnglish();
                    if (param.isNumber())
                    {
                        int id = Convert.ToInt32(param);
                        data = data.Where(a => a.Id.Equals(id));
                    }
                    else
                    {
                        data = data.Where(a => a.Id.Equals(0));
                    }
                    break;
                case "discount":
                    param = param.PersianToEnglish();
                    if (param.isNumber())
                    {
                        int discount = Convert.ToInt32(param);
                        data = data.Where(a => a.Discount.Equals(discount));
                    }
                    else
                    {
                        data = data.Where(a => a.Id.Equals(0));
                    }
                    break;
                case "discountRange":
                    if (param1.HasValue && param2.HasValue)
                    {
                        if (param1.Value < param2.Value)
                        {
                            data = data.Where(a => a.Discount >= param1.Value && a.Discount <= param2.Value);
                            break;
                        }
                    }
                    data = data.Where(a => a.Discount.Equals(-1));
                    break;
                case "tag":
                    var tagDetail = await db.Tag.AsNoTracking().SingleAsync(a => a.Id.Equals(Convert.ToInt32(param)));
                    var productIds = await db.ProductTag.Where(a => a.TagId.Equals(tagDetail.Id)).Select(a => a.ProductId).ToListAsync();
                    data = data.Where(a => productIds.Contains(a.Id)).OrderByDescending(a => a.Id);
                    break;
                default:
                    break;
            }
            ViewBag.filterBy = filterBy;
            ViewBag.param = param;
            ViewBag.param1 = param1;
            ViewBag.param2 = param2;
            var pageNum = pageNumber ?? 1;
            var onePageOfData = await data.OrderByDescending(a => a.Id).ToPagedListAsync(pageNum, 15);
            ViewBag.data = onePageOfData;
            return PartialView("_Product");
        }

        [HttpPost]
        public async Task<JsonResult> ChangeProductStatus(int id, string type)
        {
            var p = await db.Product.FindAsync(id);
            if (type == "status")
            {
                if (p.Status)
                {
                    p.Status = false;
                }
                else
                {
                    p.Status = true;
                }
            }
            else
            {
                if (p.AvailabilityStatus)
                {
                    p.AvailabilityStatus = false;
                }
                else
                {
                    p.AvailabilityStatus = true;
                }
            }
            db.Update(p);
            try
            {
                await db.SaveChangesAsync();
                return Json(true);
            }
            catch (Exception)
            {
                return Json(false);
            }
        }

        public async Task<IActionResult> CreateProduct()
        {
            ViewData["Size"] = await db.Size.AsNoTracking().Where(a => a.Status).OrderBy(a => a.Sort).ToListAsync();
            return View("~/Views/Admin/Create/Product.cshtml");
        }

        [HttpPost]
        public async Task<IActionResult> CreateProduct(Product p, List<int> Sizes)
        {
            if (ModelState.IsValid)
            {
                if (!Sizes.Any())
                {
                    TempData["msg"] = "عملیات با خطا مواجه شد. جزئیات: خطای اعتبار سنجی فرم رخ داده است؛ لطفا سایز ها را بررسی کنید. |danger";
                    return RedirectToAction("Product");
                }

                p.Status = false;
                p.AvailabilityStatus = false;
                p.LastUpdate = DateTime.Now;
                db.Add(p);
                try
                {
                    await db.SaveChangesAsync();

                    string shortLink = _linkTools.GenerateShortLink(5, ShortLinkType.Product);
                    db.Add(new ShortLink
                    {
                        ItemId = p.Id,
                        ShortKey = shortLink,
                        Type = (byte)ShortLinkType.Product
                    });

                    foreach (var item in Sizes)
                    {
                        db.Add(new ProductSize
                        {
                            ProductId = p.Id,
                            SizeId = item
                        });
                    }

                    await db.SaveChangesAsync();
                    TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                }
                catch (Exception e)
                {
                    TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                }
            }
            else
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. جزئیات: خطای اعتبار سنجی فرم رخ داده است؛ لطفا فرم را بررسی کنید. |danger";
            }
            return RedirectToAction("Product");
        }

        [HttpGet]
        public async Task<IActionResult> EditProduct(int? id)
        {
            if (!id.HasValue)
            {
                return NotFound();
            }

            var product = await db.Product.FindAsync(id.Value);
            if (product != null)
            {
                ViewData["Size"] = await db.Size.AsNoTracking().Where(a => a.Status).OrderBy(a => a.Sort).ToListAsync();
                return View("~/Views/Admin/Edit/Product.cshtml", product);
            }
            else
            {
                return NotFound();
            }
        }

        [HttpPost]
        public async Task<IActionResult> EditProduct(Product p, List<int> Sizes)
        {
            if (ModelState.IsValid)
            {
                if (!Sizes.Any())
                {
                    TempData["msg"] = "عملیات با خطا مواجه شد. جزئیات: خطای اعتبار سنجی فرم رخ داده است؛ لطفا سایز ها را بررسی کنید. |danger";
                    return RedirectToAction("Product");
                }

                var prd = await db.Product.FindAsync(p.Id);
                if (prd.Title != p.Title)
                {
                    var path = Path.Combine(_environment.WebRootPath, "img\\product\\" + p.Id, prd.Picture);

                    string name = p.Title.ToLower().Replace(' ', '-') + "-" + Path.GetRandomFileName().Substring(0, 3);
                    string ext = Path.GetExtension(path).ToLower();
                    var fileName = name + ext;
                    var newPath = Path.Combine(_environment.WebRootPath, "img\\product\\" + p.Id, fileName);

                    var pathLg = Path.Combine(_environment.WebRootPath, "img\\product\\" + p.Id, "lg-" + prd.Picture);
                    var newPathLg = Path.Combine(_environment.WebRootPath, "img\\product\\" + p.Id, "lg-" + fileName);

                    var pathMd = Path.Combine(_environment.WebRootPath, "img\\product\\" + p.Id, "md-" + prd.Picture);
                    var newPathMd = Path.Combine(_environment.WebRootPath, "img\\product\\" + p.Id, "md-" + fileName);

                    var pathSm = Path.Combine(_environment.WebRootPath, "img\\product\\" + p.Id, "sm-" + prd.Picture);
                    var newPathSm = Path.Combine(_environment.WebRootPath, "img\\product\\" + p.Id, "sm-" + fileName);

                    try
                    {
                        System.IO.File.Move(path, newPath);
                        System.IO.File.Move(pathLg, newPathLg);
                        System.IO.File.Move(pathMd, newPathMd);
                        System.IO.File.Move(pathSm, newPathSm);

                        prd.Picture = fileName;
                        prd.Title = p.Title;
                        db.Update(prd);
                        await db.SaveChangesAsync();
                    }
                    catch (Exception e)
                    {
                        TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message}. Details: {e.InnerException.Message} |danger";
                        return RedirectToAction("Products");
                    }

                }
                prd.LastUpdate = DateTime.Now;
                prd.Discount = p.Discount;
                prd.Introduction = p.Introduction;
                prd.Price = p.Price;
                prd.Subtitle = p.Subtitle;
                prd.MetaDesc = p.MetaDesc;
                prd.BasketLimit = p.BasketLimit;
                prd.Weight = p.Weight;
                prd.Status = p.Status;
                prd.AvailabilityStatus = p.AvailabilityStatus;

                db.RemoveRange(prd.ProductSizes.AsEnumerable());
                foreach (var item in Sizes)
                {
                    db.Add(new ProductSize
                    {
                        ProductId = p.Id,
                        SizeId = item
                    });
                }

                db.Update(prd);
                try
                {
                    await db.SaveChangesAsync();
                    TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                }
                catch (DbUpdateException e)
                {
                    TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                }
            }
            else
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. جزئیات: خطای اعتبار سنجی فرم رخ داده است؛ لطفا فرم را بررسی کنید. |danger";
            }
            return RedirectToAction("Product");
        }

        [HttpPost]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            var p = await db.Product.SingleOrDefaultAsync(a => a.Id.Equals(id));
            if (p != null)
            {
                var shortLink = await db.ShortLink.SingleOrDefaultAsync(a => a.ItemId.Equals(id) && a.Type.Equals((int)ShortLinkType.Product));
                if (shortLink != null)
                {
                    db.Remove(shortLink);
                }

                string galleryPath = Path.Combine(_environment.WebRootPath, "img\\gallery\\" + p.Id);
                if (Directory.Exists(galleryPath))
                {
                    try
                    {
                        Directory.Delete(galleryPath, true);
                    }
                    catch (Exception e)
                    {
                        TempData["msg"] = $"عملیات در هنگام حذف تصاویر گالری با خطا مواجه شد. جزئیات: {e.Message} |danger";
                    }
                }
                string picturePath = Path.Combine(_environment.WebRootPath, "img\\product\\" + p.Id);
                if (Directory.Exists(picturePath))
                {
                    try
                    {
                        Directory.Delete(picturePath, true);
                    }
                    catch (Exception e)
                    {
                        TempData["msg"] = $"عملیات در هنگام حذف تصاویر محصول با خطا مواجه شد. جزئیات: {e.Message} |danger";
                    }
                }

                db.Remove(p);
                try
                {
                    await db.SaveChangesAsync();
                    TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                }
                catch (Exception e)
                {
                    TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                }
            }
            return RedirectToAction("Products");
        }

        public async Task<IActionResult> ProductGallery(int? id)
        {
            if (!id.HasValue)
            {
                return NotFound();
            }
            var p = await db.Product.FindAsync(id);
            if (p == null)
            {
                return NotFound();
            }
            ViewData["prd"] = p;
            ViewData["url"] = await db.Config.Select(a => a.Domain).FirstAsync();
            return View(await db.ProductGallery.Where(a => a.ProductId.Equals(id)).AsNoTracking().ToListAsync());
        }

        [HttpPost]
        public async Task<IActionResult> UploadPrdImg(IFormFile prdImg, int prdId)
        {
            var validTypes = new string[] { "image/jpeg", "image/png", "image/webp" };
            if (!validTypes.Contains(prdImg.ContentType))
            {
                TempData["msg"] = "فرمت فایل ارسالی مجاز نیست. |danger";
                return Redirect(Request.Headers["Referer"].ToString());
            }

            if (!Directory.Exists(Path.Combine(_environment.WebRootPath, "img\\product\\" + prdId)))
            {
                Directory.CreateDirectory(Path.Combine(_environment.WebRootPath, "img\\product\\" + prdId));
            }

            var prd = await db.Product.FindAsync(prdId);

            string name = prd.Title.ToLower().Replace(' ', '-') + "-" + Path.GetRandomFileName().Substring(0, 3);
            string ext = Path.GetExtension(prdImg.FileName).ToLower();
            var fileName = name + ext;
            var path = Path.Combine(_environment.WebRootPath, "img\\product\\" + prdId, fileName);

            using (var stream = new FileStream(path, FileMode.Create))
            {
                await prdImg.CopyToAsync(stream);
            }

            using (Image img = Image.FromStream(prdImg.OpenReadStream()))
            {
                var x = img.Resize(400, 400, true);
                var pathLg = Path.Combine(_environment.WebRootPath, "img\\product\\" + prdId, "lg-" + fileName);
                x.Save(pathLg);
            }

            using (Image img = Image.FromStream(prdImg.OpenReadStream()))
            {
                var x = img.Resize(250, 250, true);
                var pathMd = Path.Combine(_environment.WebRootPath, "img\\product\\" + prdId, "md-" + fileName);
                x.Save(pathMd);
            }

            using (Image img = Image.FromStream(prdImg.OpenReadStream()))
            {
                var x = img.Resize(70, 70, true);
                var pathSm = Path.Combine(_environment.WebRootPath, "img\\product\\" + prdId, "sm-" + fileName);
                x.Save(pathSm);
            }

            prd.Picture = fileName;
            db.Product.Update(prd);
            try
            {
                await db.SaveChangesAsync();
                TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
            }
            catch (DbUpdateException e)
            {
                TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
            }
            return Redirect(Request.Headers["Referer"].ToString());
        }

        [HttpPost]
        public async Task<IActionResult> UploadPrdTagImg(IFormFile prdTagImg, int prdId)
        {
            var validTypes = new string[] { "image/jpeg", "image/png", "image/webp" };
            if (!validTypes.Contains(prdTagImg.ContentType))
            {
                TempData["msg"] = "فرمت فایل ارسالی مجاز نیست. |danger";
                return Redirect(Request.Headers["Referer"].ToString());
            }

            if (!Directory.Exists(Path.Combine(_environment.WebRootPath, "img\\product\\" + prdId)))
            {
                Directory.CreateDirectory(Path.Combine(_environment.WebRootPath, "img\\product\\" + prdId));
            }

            var prd = await db.Product.FindAsync(prdId);

            var fileName = Path.GetRandomFileName() + Path.GetExtension(prdTagImg.FileName).ToLower();
            var path = Path.Combine(_environment.WebRootPath, "img\\product\\" + prdId, fileName);

            using (var stream = new FileStream(path, FileMode.Create))
            {
                await prdTagImg.CopyToAsync(stream);
            }
            prd.TagPicture = fileName;
            db.Product.Update(prd);
            try
            {
                await db.SaveChangesAsync();
                TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
            }
            catch (DbUpdateException e)
            {
                TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
            }
            return Redirect(Request.Headers["Referer"].ToString());
        }

        [HttpPost]
        public async Task<JsonResult> UploadProductGallery(List<IFormFile> images, int prdId)
        {
            if (images != null)
            {
                if (!Directory.Exists(Path.Combine(_environment.WebRootPath, "img\\gallery\\" + prdId)))
                {
                    Directory.CreateDirectory(Path.Combine(_environment.WebRootPath, "img\\gallery\\" + prdId));
                }

                foreach (var image in images)
                {
                    string name = Path.GetRandomFileName();
                    string ext = Path.GetExtension(image.FileName).ToLower();

                    var fileName = name + ext;
                    var path = Path.Combine(_environment.WebRootPath, "img\\gallery\\" + prdId, fileName);

                    using (var stream = new FileStream(path, FileMode.Create))
                    {
                        await image.CopyToAsync(stream);
                    }

                    using (Image img = Image.FromStream(image.OpenReadStream()))
                    {
                        var x = img.Resize(70, 70, true);
                        var pathSm = Path.Combine(_environment.WebRootPath, "img\\gallery\\" + prdId, "sm-" + fileName);
                        x.Save(pathSm);
                    }

                    db.Add(new ProductGallery { ImageName = fileName, ProductId = prdId });
                    try
                    {
                        await db.SaveChangesAsync();
                    }
                    catch (DbUpdateException)
                    {
                        return Json(false);
                    }
                }
                return Json(true);
            }
            else
            {
                return Json(false);
            }
        }

        [HttpPost]
        public JsonResult RemoveProductPicture(int type, int productId, int picId)
        {
            string msg;
            string status;
            if (type == 0)
            {
                if (Directory.Exists(Path.Combine(_environment.WebRootPath, "img", "product", productId.ToString())))
                {
                    try
                    {
                        Directory.Delete(Path.Combine(_environment.WebRootPath, "img", "product", productId.ToString()), true);
                        var p = db.Product.Find(productId);
                        p.Picture = "";
                        p.TagPicture = "";
                        db.Product.Update(p);
                        try
                        {
                            db.SaveChanges();
                            msg = "تصویر با موفقیت حذف شد.";
                            status = "success";
                        }
                        catch (DbUpdateException e)
                        {
                            msg = "خطای سرور: " + e.Message;
                            status = "danger";
                        }
                    }
                    catch (Exception e)
                    {
                        msg = "خطای سرور: " + e.Message;
                        status = "danger";
                    }
                }
                else
                {
                    msg = "تصویر پیدا نشد!";
                    status = "danger";
                }
            }
            else
            {
                var item = db.ProductGallery.Find(picId);
                var path = Path.Combine(_environment.WebRootPath, "img\\gallery\\" + productId, item.ImageName);
                if (System.IO.File.Exists(path))
                {
                    try
                    {
                        System.IO.File.Delete(path);
                        if (System.IO.File.Exists(Path.Combine(_environment.WebRootPath, "img\\gallery\\" + productId, "sm-" + item.ImageName)))
                        {
                            System.IO.File.Delete(Path.Combine(_environment.WebRootPath, "img\\gallery\\" + productId, "sm-" + item.ImageName));
                        }
                        db.Remove(item);
                        try
                        {
                            db.SaveChanges();
                            msg = "تصویر با موفقیت حذف شد.";
                            status = "success";
                        }
                        catch (DbUpdateException e)
                        {
                            msg = "خطای سرور: " + e.Message;
                            status = "danger";
                        }
                    }
                    catch (Exception e)
                    {
                        msg = "خطای سرور: " + e.Message;
                        status = "danger";
                    }
                }
                else
                {
                    msg = "تصویر پیدا نشد!";
                    status = "danger";
                }
            }
            return Json(new { msg, status });
        }

        [HttpPost]
        public async Task<IActionResult> RemoveProductTagPicture(int id)
        {
            var p = await db.Product.FindAsync(id);
            string path = Path.Combine(_environment.WebRootPath, "img\\product", id.ToString(), p.TagPicture);
            try
            {
                if (System.IO.File.Exists(path))
                {
                    System.IO.File.Delete(path);
                }
                p.TagPicture = "";
                db.Update(p);
                await db.SaveChangesAsync();
                TempData["msg"] = "عملیات موفقیت آمیز بود |success";
            }
            catch (Exception)
            {
                throw;
            }
            return Redirect(Request.Headers["Referer"].ToString());
        }

        [HttpPost]
        public async Task<JsonResult> GetProductTags(int id)
        {
            var currentTags = await db.ProductTag.Where(a => a.ProductId.Equals(id)).Select(a => new GetProductTagsVM { ProductTagId = a.Id, TagId = a.Tag.Id, TagName = a.Tag.Name }).ToListAsync();

            var allTags = await db.Tag.AsNoTracking().Where(a => a.Type.Equals((byte)TagType.Product) && !currentTags.Select(a => a.TagId).Contains(a.Id)).Select(a => new { a.Id, a.Name }).OrderByDescending(a => a.Id).ToListAsync();

            return Json(new { allTags, currentTags });
        }

        [HttpPost]
        public async Task<JsonResult> RemoveProductTag(int id)
        {
            db.Remove(await db.ProductTag.FindAsync(id));
            try
            {
                await db.SaveChangesAsync();
                return Json(true);
            }
            catch (Exception)
            {
                return Json(false);
            }
        }

        [HttpPost]
        public async Task<JsonResult> AddProductTag(int tagId, int productId)
        {
            int p = await db.ProductTag.CountAsync(a => a.ProductId.Equals(productId) && a.TagId.Equals(tagId));
            if (p == 0)
            {
                var pt = new ProductTag
                {
                    ProductId = productId,
                    TagId = tagId
                };
                db.Add(pt);
                try
                {
                    await db.SaveChangesAsync();
                    return Json(pt.Id);
                }
                catch (Exception)
                {
                    return Json(0);
                }
            }
            else
                return Json(-1);
        }

        [HttpGet]
        public async Task<IActionResult> Size()
        {
            return View(await db.Size.OrderBy(a => a.Sort).ToListAsync());
        }

        [HttpPost]
        public async Task<IActionResult> Size(Bioop.Data.Size s)
        {
            if (ModelState.IsValid)
            {
                if (await db.Size.AnyAsync(a => a.Sort.Equals(s.Sort)))
                {
                    TempData["msg"] = "ترتیب انتخابی شما تکراری است. |danger";
                    return RedirectToAction("Size");
                }
                db.Add(s);
                try
                {
                    await db.SaveChangesAsync();
                    TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                }
                catch (Exception e)
                {
                    TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                }
            }
            else
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. لطفا مقادیر فرم را بررسی و دوباره ارسال کنید. |danger";
            }
            return RedirectToAction("Size");
        }

        [HttpGet]
        public async Task<PartialViewResult> EditSize(int id)
        {
            return PartialView("~/Views/Admin/Edit/Size.cshtml", await db.Size.FindAsync(id));
        }

        [HttpPost]
        public async Task<IActionResult> EditSize(Bioop.Data.Size s)
        {
            if (ModelState.IsValid)
            {
                if (await db.Size.AnyAsync(a => a.Sort.Equals(s.Sort) && !a.Id.Equals(s.Id)))
                {
                    TempData["msg"] = "ترتیب انتخابی شما تکراری است. |danger";
                    return RedirectToAction("Size");
                }
                var item = await db.Size.FindAsync(s.Id);
                item.Height = s.Height;
                item.Width = s.Width;
                item.Title = s.Title;
                item.Sort = s.Sort;
                item.Status = s.Status;
                item.Subtitle = s.Subtitle;

                db.Update(item);
                try
                {
                    await db.SaveChangesAsync();
                    TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                }
                catch (Exception e)
                {
                    TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                }
            }
            else
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. لطفا مقادیر فرم را بررسی و دوباره ارسال کنید. |danger";
            }
            return RedirectToAction("Size");
        }

        [HttpGet]
        public async Task<IActionResult> ProductColor(int? id)
        {
            if (!id.HasValue)
            {
                return NotFound("Fuck You Wren. LOL");
            }
            if (!await db.Product.AnyAsync(a=>a.Id.Equals(id.Value)))
            {
                return NotFound();
            }
            return View(await db.Product.FindAsync(id.Value));
        }

        [HttpPost]
        public async Task<IActionResult> ProductColor([Bind("Title,Hex,ProductId")]ProductColor p)
        {
            if (ModelState.IsValid)
            {
                db.Add(p);
                try
                {
                    await db.SaveChangesAsync();
                    TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                }
                catch (Exception e)
                {
                    TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                }
            }
            else
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. لطفا مقادیر فرم را بررسی و دوباره ارسال کنید. |danger";
            }
            return RedirectToAction("ProductColor", new { id = p.ProductId });
        }

        [HttpGet]
        public async Task<PartialViewResult> EditProductColor(int id)
        {
            return PartialView("~/Views/Admin/Edit/ProductColor.cshtml", await db.ProductColor.FindAsync(id));
        }

        [HttpPost]
        public async Task<IActionResult> EditProductColor(ProductColor p)
        {
            if (ModelState.IsValid)
            {
                var item = await db.ProductColor.FindAsync(p.Id);
                item.Hex = p.Hex;
                item.ProductId = p.ProductId;
                item.Title = p.Title;
                db.Update(item);
                try
                {
                    await db.SaveChangesAsync();
                    TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                }
                catch (Exception e)
                {
                    TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                }
            }
            else
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. لطفا مقادیر فرم را بررسی و دوباره ارسال کنید. |danger";
            }
            return RedirectToAction("ProductColor", new { id = p.ProductId });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteProductColor(int id)
        {
            db.Remove(await db.ProductColor.FindAsync(id));
            try
            {
                await db.SaveChangesAsync();
                TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
            }
            catch (Exception e)
            {
                TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
            }
            return Redirect(Request.Headers["Referer"].ToString());
        }

        [HttpGet]
        public async Task<IActionResult> ProductPageBackground()
        {
            return View(await db.ProductPageBackground.OrderByDescending(a => a.Id).ToListAsync());
        }

        [HttpPost]
        public async Task<IActionResult> ProductPageBackground(ProductPageBackground p, IFormFile img)
        {
            if (ModelState.IsValid)
            {
                if (img != null)
                {
                    var validTypes = new string[] { "image/jpeg", "image/png", "image/webp" };
                    if (!validTypes.Contains(img.ContentType))
                    {
                        TempData["msg"] = "فرمت فایل ارسالی مجاز نیست. |danger";
                        return Redirect(Request.Headers["Referer"].ToString());
                    }

                    var fileName = Path.GetRandomFileName() + Path.GetExtension(img.FileName).ToLower();
                    var path = Path.Combine(_environment.WebRootPath, "img", fileName);

                    using (var stream = new FileStream(path, FileMode.Create))
                    {
                        await img.CopyToAsync(stream);
                    }
                    p.Name = fileName;
                    db.Add(p);
                    try
                    {
                        await db.SaveChangesAsync();
                        TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                    }
                    catch (Exception e)
                    {
                        TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                    }
                }
                else
                {
                    TempData["msg"] = "عملیات با خطا مواجه شد. لطفا یک تصویر انتخاب کنید. |danger";
                }
            }
            else
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. لطفا مقادیر فرم را بررسی و دوباره ارسال کنید. |danger";
            }
            return RedirectToAction("ProductPageBackground");
        }

        [HttpGet]
        public async Task<IActionResult> EditProductPageBackground(int id)
        {
            return PartialView("~/Views/Admin/Edit/ProductPageBackground.cshtml", await db.ProductPageBackground.FindAsync(id));
        }

        [HttpPost]
        public async Task<IActionResult> EditProductPageBackground(ProductPageBackground p)
        {
            if (ModelState.IsValid)
            {
                var item = await db.ProductPageBackground.FindAsync(p.Id);
                item.Title = p.Title;
                item.Status = p.Status;
                db.Update(item);
                try
                {
                    await db.SaveChangesAsync();
                    TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                }
                catch (Exception e)
                {
                    TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                }
            }
            else
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. لطفا مقادیر فرم را بررسی و دوباره ارسال کنید. |danger";
            }
            return RedirectToAction("ProductPageBackground");
        }

        [HttpPost]
        public async Task<IActionResult> DeleteProductPageBackground(int id)
        {
            var item = await db.ProductPageBackground.FindAsync(id);
            if (System.IO.File.Exists(Path.Combine(_environment.WebRootPath, "img", item.Name)))
            {
                try
                {
                    System.IO.File.Delete(Path.Combine(_environment.WebRootPath, "img", item.Name));
                }
                catch (Exception e)
                {
                    throw e;
                }
            }
            db.Remove(item);
            try
            {
                await db.SaveChangesAsync();
                TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
            }
            catch (Exception e)
            {
                TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
            }
            return RedirectToAction("ProductPageBackground");
        }

        [HttpGet]
        public async Task<IActionResult> SpecialOffer()
        {
            return View(await db.SpecialOfferQueue.OrderBy(a => a.Sort).ToListAsync());
        }

        [HttpPost]
        public async Task<IActionResult> SpecialOffer(SpecialOfferQueue s)
        {
            if (ModelState.IsValid)
            {
                var lastItem = await db.SpecialOfferQueue.OrderByDescending(a => a.Sort).FirstOrDefaultAsync();
                if (lastItem == null)
                {
                    s.Sort = 1;
                }
                else
                {
                    s.Sort = (short)(lastItem.Sort + 1);
                }
                s.IsActive = false;
                db.Add(s);
                try
                {
                    await db.SaveChangesAsync();
                    TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                }
                catch (Exception e)
                {
                    TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                }
            }
            else
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. لطفا مقادیر فرم را بررسی و دوباره ارسال کنید. |danger";
            }
            return RedirectToAction("SpecialOffer");
        }

        [HttpGet]
        public async Task<PartialViewResult> EditSpecialOffer(string id)
        {
            return PartialView("~/Views/Admin/Edit/SpecialOffer.cshtml", await db.SpecialOfferQueue.FindAsync(id));
        }

        [HttpPost]
        public async Task<IActionResult> EditSpecialOffer(SpecialOfferQueue s)
        {
            if (ModelState.IsValid)
            {
                if (await db.SpecialOfferQueue.CountAsync(a => a.Status) < 3)
                {
                    if (!s.Status)
                    {
                        TempData["msg"] = "کمتر از دو صف غیر فعال مجاز نیست. |danger";
                        return RedirectToAction("SpecialOffer");
                    }
                }

                var item = await db.SpecialOfferQueue.FindAsync(s.Id);
                item.ExpireHour = s.ExpireHour;
                item.IsActive = s.IsActive;

                db.Update(item);

                try
                {
                    await db.SaveChangesAsync();
                    TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                }
                catch (Exception e)
                {
                    TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                }
            }
            else
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. لطفا مقادیر فرم را بررسی و دوباره ارسال کنید. |danger";
            }
            return RedirectToAction("SpecialOffer");
        }

        //[HttpPost]
        //public async Task<IActionResult> DeleteSpecialOffer(string id)
        //{
        //    db.Remove(await db.SpecialOfferQueue.FindAsync(id));
        //    try
        //    {
        //        await db.SaveChangesAsync();
        //        TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
        //    }
        //    catch (Exception e)
        //    {
        //        TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
        //    }
        //    return RedirectToAction("SpecialOffer");
        //}

        [HttpGet]
        public async Task<IActionResult> SpecialOfferDetail(string id)
        {
            return View(await db.SpecialOfferQueue.FindAsync(id));
        }

        [HttpPost]
        public async Task<IActionResult> SpecialOfferDetail(CreateSpecialOfferDetailVM s)
        {
            if (ModelState.IsValid)
            {
                db.Add(new SpecialOfferQueueDetail
                {
                    OffPercent = s.Discount,
                    ProductId = s.ProductId,
                    SpecialOfferQueueId = s.SpecialOfferQueueId
                });

                try
                {
                    await db.SaveChangesAsync();
                    TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                }
                catch (Exception e)
                {
                    TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                }
            }
            else
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. لطفا مقادیر فرم را بررسی و دوباره ارسال کنید. |danger";
            }
            return RedirectToAction("SpecialOfferDetail", new { id = s.SpecialOfferQueueId });
        }

        [HttpGet]
        public async Task<PartialViewResult> GetProductListPartial(int? pageNumber, string keyword, string specialOfferId)
        {
            var iDetail = await db.SpecialOfferQueueDetail.Where(a => a.SpecialOfferQueueId.Equals(specialOfferId)).Select(a => a.ProductId).ToListAsync();
            IQueryable<ProductListVM> data;
            if (string.IsNullOrWhiteSpace(keyword))
            {
                data = db.Product.AsNoTracking().Where(a => !iDetail.Contains(a.Id) && !string.IsNullOrEmpty(a.Picture)).Select(a => new ProductListVM
                {
                    Id = a.Id,
                    Subtitle = a.Subtitle,
                    Title = a.Title,
                    Picture = a.Picture
                }).OrderByDescending(a => a.Id);
            }
            else
            {
                data = db.Product.AsNoTracking().Where(a => a.Title.Contains(keyword) && !iDetail.Contains(a.Id) && !string.IsNullOrEmpty(a.Picture)).Select(a => new ProductListVM
                {
                    Id = a.Id,
                    Subtitle = a.Subtitle,
                    Title = a.Title,
                    Picture = a.Picture
                }).OrderByDescending(a => a.Id);
            }
            var pageNum = pageNumber ?? 1;
            var onePageOfData = await data.ToPagedListAsync(pageNum, 15);
            ViewBag.data = onePageOfData;
            ViewBag.keyword = keyword;
            ViewBag.specialOfferId = specialOfferId;
            return PartialView("_ProductListPartial");
        }

        [HttpGet]
        public async Task<PartialViewResult> GetProductDetailPartial(int id, string specialOfferId)
        {
            ViewData["specialOfferId"] = specialOfferId;
            ViewData["product"] = await db.Product.AsNoTracking().SingleAsync(a => a.Id.Equals(id));
            return PartialView("_ProductDetailPartial");
        }

        [HttpGet]
        public async Task<PartialViewResult> EditSpecialOfferDetail(string id)
        {
            return PartialView("~/Views/Admin/Edit/SpecialOfferQueueDetail.cshtml", await db.SpecialOfferQueueDetail.FindAsync(id));
        }

        [HttpPost]
        public async Task<IActionResult> EditSpecialOfferDetail(SpecialOfferQueueDetail s)
        {
            if (ModelState.IsValid)
            {
                var item = await db.SpecialOfferQueueDetail.FindAsync(s.Id);
                item.OffPercent = s.OffPercent;
                db.Update(item);

                try
                {
                    await db.SaveChangesAsync();
                    TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                }
                catch (Exception e)
                {
                    TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                }
            }
            else
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. لطفا مقادیر فرم را بررسی و دوباره ارسال کنید. |danger";
            }
            return Redirect(Request.Headers["Referer"].ToString());
        }

        public async Task<IActionResult> DeleteSpecialOfferDetail(string id)
        {
            db.Remove(await db.SpecialOfferQueueDetail.FindAsync(id));
            try
            {
                await db.SaveChangesAsync();
                TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
            }
            catch (Exception e)
            {
                TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
            }
            return Redirect(Request.Headers["Referer"].ToString());
        }

        [HttpGet]
        public async Task<IActionResult> Order(byte? status, int? pageNumber)
        {
            if (!status.HasValue)
            {
                return BadRequest();
            }
            var data = db.Order.Where(a => a.IsFinally && a.Status.Equals(status.Value)).OrderBy(a => a.PaymentDate.Value);
            var pageNum = pageNumber ?? 1;
            var onePageOfData = await data.ToPagedListAsync(pageNum, 10);
            ViewBag.data = onePageOfData;
            ViewBag.status = status.Value;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Order(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return BadRequest();
            }
            return PartialView("_OrderDetail", await db.Order.FindAsync(id));
        }

        public async Task<IActionResult> OrderActions(string id, byte status, string code)
        {
            var order = await db.Order.FindAsync(id);
            if (order != null)
            {
                order.LastUpdate = DateTime.Now;
                if (status == (byte)OrderStatus.PaymentDone)
                {
                    foreach (var item in order.OrderDetails)
                    {
                        //finding product foreach item in orderdetail
                        var prd = item.Product;

                        prd.SalesCount += item.Count;
                        db.Update(prd);
                    }
                    order.Status = (byte)OrderStatus.Proccessing;
                    db.Update(order);
                    try
                    {
                        await db.SaveChangesAsync();
                        //var res = await _smsSender.SendPattern(order.User.PhoneNumber, $"{order.OrderNumber}|{order.User.Firstname} {order.User.Lastname}", "order1");
                        TempData["msg"] = "عملیات با موفقیت انجام شد. |success";
                        return Redirect(Request.Headers["Referer"].ToString());
                    }
                    catch (Exception e)
                    {
                        TempData["msg"] = $"خطا در ذخیره اطلاعات: {e.InnerException} |danger";
                    }
                }
                else if (status == (byte)OrderStatus.Proccessing)
                {
                    if (string.IsNullOrWhiteSpace(code))
                    {
                        TempData["msg"] = "لطفا کد رهگیری مرسوله را وارد کنید. |danger";
                        return Redirect(Request.Headers["Referer"].ToString());
                    }
                    order.TrackingCode = code;
                    order.Status = (byte)OrderStatus.Sent;
                    db.Update(order);
                    try
                    {
                        await db.SaveChangesAsync();
                        //var res = await _smsSender.SendPattern(order.User.PhoneNumber, $"{order.OrderNumber}|{order.User.Firstname} {order.User.Lastname}|{code}", "order3");
                        TempData["msg"] = "عملیات با موفقیت انجام شد. |success";
                        return Redirect(Request.Headers["Referer"].ToString());
                    }
                    catch (Exception e)
                    {
                        TempData["msg"] = $"خطا در ذخیره اطلاعات: {e.InnerException} |danger";
                    }
                }
                else if (status == (byte)OrderStatus.Sent)
                {
                    order.Status = (byte)OrderStatus.Completed;
                    db.Update(order);
                }
                else
                {
                    return BadRequest();
                }
                try
                {
                    await db.SaveChangesAsync();
                    TempData["msg"] = "عملیات با موفقیت انجام شد. |success";
                }
                catch (Exception e)
                {
                    TempData["msg"] = $"خطا در ذخیره اطلاعات: {e.InnerException} |danger";
                }
            }
            else
            {
                return BadRequest();
            }
            return Redirect(Request.Headers["Referer"].ToString());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeletePendingOrders()
        {
            var orders = await db.Order.Where(a => a.Status.Equals(0) && a.Date < DateTime.Now.AddDays(-30)).ToListAsync();
            if (orders.Count > 0)
            {
                db.RemoveRange(orders.AsEnumerable());
                try
                {
                    await db.SaveChangesAsync();
                    TempData["msg"] = "عملیات با موفقیت انجام شد. |success";
                }
                catch (Exception e)
                {
                    TempData["msg"] = $"خطا در ذخیره اطلاعات: {e.InnerException} |danger";
                }
            }
            else
            {
                TempData["msg"] = "عملیات با موفقیت انجام شد. |success";
            }
            return Redirect(Request.Headers["Referer"].ToString());
        }

        [HttpGet]
        public IActionResult Search()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Search(int? pageNumber, string param, string filterBy)
        {
            if (!string.IsNullOrWhiteSpace(param))
            {
                IQueryable<Order> i;
                if (filterBy == "mobile")
                {
                    var user = await _userManager.Users.Where(a => a.UserName.Equals(param)).SingleOrDefaultAsync();
                    if (user != null)
                    {
                        i = db.Order.Where(a => a.UserId.Equals(user.Id) && a.IsFinally && a.Status >= (byte)OrderStatus.PaymentDone);
                    }
                    else
                    {
                        i = db.Order.Where(a => a.Id.Equals("1"));
                    }
                }
                else
                {
                    i = db.Order.Where(a => a.OrderNumber.Contains(param) && a.IsFinally && a.Status >= (byte)OrderStatus.PaymentDone);
                }
                var pageNum = pageNumber ?? 1;
                var onePageOfData = await i.OrderByDescending(a => a.PaymentDate.Value).ToPagedListAsync(pageNum, 10);
                ViewBag.data = onePageOfData;
                ViewBag.param = param;
                ViewBag.filterBy = filterBy;
            }
            return PartialView("_Search");
        }
    }
}