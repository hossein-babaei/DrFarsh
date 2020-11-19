using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Gheytaran.Data;
using Gheytaran.Models;
using Helpers;
using MD.PersianDateTime.Standard;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ResizeImageASPNETCore;
using RestSharp;
using X.PagedList;

namespace Gheytaran.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext db;
        private readonly SMSSender _smsSender;
        private readonly ILinkTools _linkTools;
        private readonly IWebHostEnvironment _environment;
        private readonly IHttpContextAccessor _httpContext;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly UserManager<ApplicationUser> _userManager;

        private readonly Calculator _calculator = new Calculator();

        public AdminController(
            ApplicationDbContext context,
            SMSSender smsSender,
            ILinkTools linkTools,
            IWebHostEnvironment environment,
            IHttpContextAccessor httpContext,
            RoleManager<IdentityRole> roleManager,
            UserManager<ApplicationUser> userManager)
        {
            db = context;
            _smsSender = smsSender;
            _linkTools = linkTools;
            _environment = environment;
            _httpContext = httpContext;
            _roleManager = roleManager;
            _userManager = userManager;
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
            var uf = new UploadedFile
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

        public async Task<IActionResult> Index()
        {
            string userId = _userManager.GetUserId(User);
            var now = DateTime.Now;
            var orders = db.Order.AsNoTracking().Where(a => a.Status > (byte)OrderStatus.Initial);
            var contact = db.ContactUs.AsNoTracking().AsQueryable();

            var model = new AdminDashboardVM
            {
                Ip = _httpContext.HttpContext?.Connection?.RemoteIpAddress?.ToString(),
                Comments = await db.Comment.AsNoTracking().CountAsync(a => !a.IsConfirmed),
                Users = await _userManager.Users.AsNoTracking().CountAsync(),
                UnConfirmedUsers = await _userManager.Users.AsNoTracking().CountAsync(a => !a.PhoneNumberConfirmed),
                TodaysRegister = await _userManager.Users.AsNoTracking().CountAsync(a => a.RegisterDate.Date == now.Date),
                Order0 = await orders.CountAsync(a => a.Status.Equals(0)),
                Order1 = await orders.CountAsync(a => a.Status.Equals(1)),
                Order2 = await orders.CountAsync(a => a.Status.Equals(2)),
                Order3 = await orders.CountAsync(a => a.Status.Equals(3)),
                Order4 = await orders.CountAsync(a => a.Status.Equals(4)),
                TotalContact = await contact.CountAsync(),
                UnreadContact = await contact.CountAsync(a => !a.IsRead),
                UnAnsweredContact = await contact.CountAsync(a => !a.AnswerDate.HasValue),
                TotalProduct = await db.Product.AsNoTracking().CountAsync(),
                UncompletedProducts = await db.Product.AsNoTracking().CountAsync(a => string.IsNullOrEmpty(a.Picture) || a.ProductAttrs.Count == 0 || a.ProductVariants.Count == 0),
                InventoryNotification = await db.ProductVariant.AsNoTracking().CountAsync(a => a.Stock == 0)
            };
            return View(model);
        }

        [HttpPost]
        public async Task<JsonResult> GetSmsCredit()
        {
            var credentials = await db.Config.AsNoTracking().Select(a => new { a.SmsPass, a.SmsUser }).FirstAsync();
            var client = new RestClient("http://188.0.240.110/api/select");
            var request = new RestRequest(Method.POST);
            request.AddHeader("Cache-Control", "no-cache");
            request.AddHeader("Content-Type", "application/json");
            request.AddParameter("undefined", "{\"op\" : \"credit\",\"uname\" : \"" + credentials.SmsUser + "\",\"pass\":  \"" + credentials.SmsPass + "\"}", ParameterType.RequestBody);
            IRestResponse response = await client.ExecuteAsync(request);
            List<string> result = Newtonsoft.Json.JsonConvert.DeserializeObject<List<string>>(response.Content);
            return Json(Convert.ToDouble(result[1]).ToString("N0"));
        }

        [HttpPost]
        [ResponseCache(Duration = 60)]
        public async Task<JsonResult> AdminNotifications()
        {
            var orders = db.Order.AsNoTracking().Where(a => a.Status > (byte)OrderStatus.Initial);
            int order1 = await orders.Where(a => a.Status == (byte)OrderStatus.PaymentDone).CountAsync();
            int order2 = await orders.Where(a => a.Status == (byte)OrderStatus.Proccessing).CountAsync();
            int order3 = await orders.Where(a => a.Status == (byte)OrderStatus.Sent).CountAsync();
            int order4 = await orders.Where(a => a.Status == (byte)OrderStatus.Completed).CountAsync();
            int contacts = await db.ContactUs.AsNoTracking().Where(a => !a.IsRead).CountAsync();
            int comments = await db.Comment.AsNoTracking().CountAsync(a => !a.IsConfirmed);

            string userId = _userManager.GetUserId(User);

            int sum = order1 + order2 + order3 + order4 + contacts + comments;

            return Json(new { order1, order2, order3, order4, contacts, comments, sum });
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
        public async Task<IActionResult> Config()
        {
            return View(await db.Config.AsNoTracking().FirstAsync());
        }

        [HttpPost]
        public async Task<JsonResult> Config(Config c)
        {
            string status;
            string msg;
            if (ModelState.IsValid)
            {
                db.Update(c);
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
            string path = type switch
            {
                "logo" => Path.Combine(_environment.WebRootPath, "img\\logo.png"),
                _ => ""
            };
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
                    var up = new UploadedFile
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

        #region PaymentPortal
        [HttpGet]
        public async Task<IActionResult> PaymentPortal()
        {
            return View(await db.PaymentPortal.AsNoTracking().OrderBy(a => a.Title).ToListAsync());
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

        [HttpGet]
        public async Task<PartialViewResult> EditPaymentPortal(int id)
        {
            return PartialView("~/Views/Admin/Edit/PaymentPortal.cshtml", await db.PaymentPortal.FindAsync(id));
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
        #endregion

        #region Tag
        [HttpGet]
        public async Task<IActionResult> Tag(int? pageNumber)
        {
            var pageNum = pageNumber ?? 1;
            var onePageOfData = await db.Tag.AsNoTracking().OrderByDescending(a => a.Id).ToPagedListAsync(pageNum, 10);
            ViewBag.data = onePageOfData;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Tag(Tag t)
        {
            if (ModelState.IsValid)
            {
                if (await db.Tag.AnyAsync(a => a.UniqueName.Equals(t.UniqueName)))
                {
                    TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: مسیر {t.UniqueName} قبلا ثبت شده است. |danger";
                    return Redirect(Request.Headers["Referer"].ToString());
                }

                db.Add(t);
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

        [HttpPost]
        public async Task<JsonResult> TagDuplicate(string value)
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
                if (await db.Tag.AsNoTracking().AnyAsync(a => a.UniqueName.Equals(value)))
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
            return PartialView("~/Views/Admin/Edit/Tag.cshtml", await db.Tag.FindAsync(id));
        }

        [HttpPost]
        public async Task<IActionResult> EditTag(Tag t)
        {
            if (ModelState.IsValid)
            {
                if (await db.Tag.AnyAsync(a => a.UniqueName.Equals(t.UniqueName) && !a.Id.Equals(t.Id)))
                {
                    TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: مسیر {t.UniqueName} قبلا ثبت شده است. |danger";
                    return Redirect(Request.Headers["Referer"].ToString());
                }

                var tag = await db.Tag.FindAsync(t.Id);
                tag.Name = t.Name;
                tag.UniqueName = t.UniqueName;
                tag.Type = t.Type;

                db.Update(tag);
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

        [HttpPost]
        public async Task<IActionResult> DeleteTag(int id)
        {
            var t = await db.Tag.FindAsync(id);
            db.Remove(t);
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

        public async Task<IActionResult> TagSearch(string title, int? pageNumber)
        {
            var pageNum = pageNumber ?? 1;
            var onePageOfData = await db.Tag.Where(a => a.Name.Contains(title) || a.UniqueName.Contains(title)).ToPagedListAsync(pageNum, 10);
            ViewBag.data = onePageOfData;
            return PartialView("_TagSearch");
        }
        #endregion

        #region Blog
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
        public async Task<IActionResult> CreateBlog(AdminBlogVM vm, string rawDate, int[] tags, IFormFile picture)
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

                            var path = Path.Combine(_environment.WebRootPath, "img\\blog");
                            if (!Directory.Exists(path))
                            {
                                Directory.CreateDirectory(path);
                            }

                            using (var stream = new FileStream(Path.Combine(path, fileName), FileMode.Create))
                            {
                                await picture.CopyToAsync(stream);
                            }

                            var dateTime = rawDate.Split(' ');
                            var date = dateTime[0];
                            var time = dateTime[1];
                            var Date = date.PersianToEnglish().Split('/');
                            var Time = time.PersianToEnglish().Split(':');

                            var b = new Blog
                            {
                                Description = vm.Description,
                                MetaDesc = vm.MetaDesc,
                                MetaTitle = vm.MetaTitle,
                                Text = vm.Text,
                                Title = vm.Title,
                                Image = fileName,
                                ViewCount = 0,
                                ApplicationUserId = _userManager.GetUserId(User),
                                Date = new PersianDateTime(Convert.ToInt32(Date[0]), Convert.ToInt32(Date[1]), Convert.ToInt32(Date[2]), Convert.ToInt32(Time[0]), Convert.ToInt32(Time[1]), Convert.ToInt32(Time[2])).ToDateTime()
                            };

                            db.Add(b);
                            try
                            {
                                await db.SaveChangesAsync();

                                string shortLink = _linkTools.GenerateShortLink(5, ShortLinkType.Blog);
                                db.ShortLink.Add(new ShortLink
                                {
                                    ItemId = b.Id,
                                    ShortKey = shortLink,
                                    Type = (byte)ShortLinkType.Blog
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

                db.Blog.Remove(i);

                var shortLink = await db.ShortLink.SingleOrDefaultAsync(a => a.ItemId.Equals(i.Id) && a.Type.Equals((byte)ShortLinkType.Blog));
                if (shortLink != null)
                {
                    db.Remove(shortLink);
                }

                try
                {
                    System.IO.File.Delete(path);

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
        #endregion

        #region User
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
            var pageNumber = p ?? 1;
            var onePageOfData = await _userManager.Users.OrderByDescending(a => a.RegisterDate).ToPagedListAsync(pageNumber, 10);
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
        #endregion

        #region Category
        [HttpGet]
        [Route("{controller:slugify}/{action:slugify}/{parent?}")]
        public async Task<IActionResult> Category(int? parent)
        {
            if (parent.HasValue && parent.Value > 0)
            {
                var parentDetail = await db.Category.AsNoTracking().Where(a => a.Id.Equals(parent.Value)).Select(a => new { a.ParentId, a.Name, a.NodeLevel }).SingleAsync();
                ViewData["parentOfParent"] = parentDetail.ParentId;
                ViewData["parentName"] = parentDetail.Name;
                ViewData["parent"] = parent.Value;
                ViewData["nodeLevel"] = parentDetail.NodeLevel + 1;
                return View(await db.Category.Where(a => a.ParentId.Equals(parent.Value)).AsNoTracking().OrderBy(a => a.Sort).ToListAsync());
            }
            else
            {
                ViewData["parent"] = 0;
                ViewData["nodeLevel"] = 1;
                return View(await db.Category.Where(a => a.ParentId.Equals(0)).AsNoTracking().OrderBy(a => a.Sort).ToListAsync());
            }
        }

        [HttpGet]
        [Route("{controller:slugify}/{action:slugify}/{parent?}/{node?}")]
        public IActionResult CreateCategory(int? parent, int? node)
        {
            if (!parent.HasValue || !node.HasValue)
                return BadRequest("missing parameter");

            ViewData["parent"] = parent.Value;
            ViewData["nodeLevel"] = node.Value;

            return View("~/Views/Admin/Create/Category.cshtml");
        }

        [HttpPost]
        public async Task<IActionResult> Category([Bind(new string[] { "Name", "ParentId", "Route", "IsActive", "NodeLevel", "Sort", "img" })] Category c, IFormFile img)
        {
            if (ModelState.IsValid)
            {
                if (await db.Category.AnyAsync(a => a.ParentId.Equals(c.ParentId) && a.Sort.Equals(c.Sort)))
                {
                    TempData["msg"] = $"در سطح فعلی دسته، تریب با شماره {c.Sort} تکراری می باشد. |danger";
                    return Redirect(Request.Headers["Referer"].ToString());
                }

                if (await db.Category.AnyAsync(a => a.Route.Equals(c.Route)))
                {
                    TempData["msg"] = "این عنوان مسیر از قبل ثبت شده است. لطفا قبل از ارسال با استفاده ار دکمه قرمز رنگ بررسی نمایید. |danger";
                    return Redirect(Request.Headers["Referer"].ToString());
                }

                if (img != null)
                {
                    var validTypes = new string[] { "image/jpeg", "image/png" };
                    if (!validTypes.Contains(img.ContentType))
                    {
                        TempData["msg"] = "فرمت فایل ارسالی مجاز نیست. |danger";
                        return Redirect(Request.Headers["Referer"].ToString());
                    }

                    if (!Directory.Exists(Path.Combine(_environment.WebRootPath, "img\\category")))
                    {
                        Directory.CreateDirectory(Path.Combine(_environment.WebRootPath, "img\\category"));
                    }

                    var fileName = Path.GetRandomFileName() + Path.GetExtension(img.FileName).ToLower();
                    var path = Path.Combine(_environment.WebRootPath, "img\\category", fileName);

                    using (var stream = new FileStream(path, FileMode.Create))
                    {
                        await img.CopyToAsync(stream);
                    }
                    c.Picture = fileName;
                }
                await db.Category.AddAsync(c);
                try
                {
                    await db.SaveChangesAsync();
                    int c1 = await db.Database.ExecuteSqlRawAsync("UPDATE Category SET IsLastNode = 0");
                    int c2 = await db.Database.ExecuteSqlRawAsync("UPDATE Category SET IsLastNode = 1 WHERE Id NOT IN (SELECT ParentId From Category)");
                    int total = c1 + c2;
                    TempData["msg"] = $"عملیات موفقیت آمیز بود. تعداد {total} سطر ویرایش شد |success";
                    return RedirectToAction("Category", new { parent = c.ParentId });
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
            return Redirect(Request.Headers["Referer"].ToString());
        }

        public async Task<JsonResult> CategoryRuoteDuplicate(string value)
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
                if (await db.Category.AnyAsync(a => a.Route.Equals(value)))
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
        public async Task<IActionResult> EditCategory(int id)
        {
            return View("~/Views/Admin/Edit/Category.cshtml", await db.Category.FindAsync(id));
        }

        [HttpPost]
        public async Task<IActionResult> SaveEditCategory(Category c, IFormFile img)
        {
            if (ModelState.IsValid)
            {
                if (await db.Category.AnyAsync(a => a.ParentId.Equals(c.ParentId) && a.Sort.Equals(c.Sort) && !a.Id.Equals(c.Id)))
                {
                    TempData["msg"] = $"در سطح فعلی دسته، تریب با شماره {c.Sort} تکراری می باشد. |danger";
                    return Redirect(Request.Headers["Referer"].ToString());
                }

                if (await db.Category.AnyAsync(a => a.Route.Equals(c.Route) && !a.Id.Equals(c.Id)))
                {
                    TempData["msg"] = "این عنوان مسیر از قبل ثبت شده است. لطفا قبل از ارسال با استفاده ار دکمه قرمز رنگ بررسی نمایید. |danger";
                    return Redirect(Request.Headers["Referer"].ToString());
                }

                var cat = await db.Category.FindAsync(c.Id);
                bool isActiveChanged = false;
                if (!cat.IsActive.Equals(c.IsActive))
                {
                    isActiveChanged = true;
                }
                cat.Name = c.Name;
                cat.Route = c.Route;
                cat.IsActive = c.IsActive;
                cat.PageContent = c.PageContent;
                cat.MetaTitle = c.MetaTitle;
                cat.MetaDesc = c.MetaDesc;

                if (img != null)
                {
                    var validTypes = new string[] { "image/jpeg", "image/png", "image/webp" };
                    if (!validTypes.Contains(img.ContentType))
                    {
                        TempData["msg"] = "فرمت فایل ارسالی مجاز نیست. |danger";
                        return Redirect(Request.Headers["Referer"].ToString());
                    }

                    if (!Directory.Exists(Path.Combine(_environment.WebRootPath, "img\\category")))
                    {
                        Directory.CreateDirectory(Path.Combine(_environment.WebRootPath, "img\\category"));
                    }
                    if (!string.IsNullOrEmpty(cat.Picture))
                    {
                        if (System.IO.File.Exists(Path.Combine(_environment.WebRootPath, "img\\category", cat.Picture)))
                        {
                            try
                            {
                                System.IO.File.Delete(Path.Combine(_environment.WebRootPath, "img\\category", cat.Picture));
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
                    var path = Path.Combine(_environment.WebRootPath, "img\\category", fileName);

                    using (var stream = new FileStream(path, FileMode.Create))
                    {
                        await img.CopyToAsync(stream);
                    }
                    cat.Picture = fileName;
                }
                db.Update(cat);

                //updating all childs
                if (isActiveChanged)
                {
                    var childs = await db.Category.Where(a => a.ParentId.Equals(cat.Id)).ToListAsync();
                    int count = childs.Count();
                    while (count > 0)
                    {
                        foreach (var item in await childs.ToListAsync())
                        {
                            item.IsActive = c.IsActive;
                            db.Update(item);
                            childs.Remove(item);
                            count--;
                            var itemChilds = await db.Category.Where(a => a.ParentId.Equals(item.Id)).ToListAsync();
                            if (itemChilds != null)
                            {
                                childs.AddRange(itemChilds);
                                count += itemChilds.Count;
                            }
                        }
                    }
                }

                try
                {
                    await db.SaveChangesAsync();
                    int c1 = await db.Database.ExecuteSqlRawAsync("UPDATE Category SET IsLastNode = 0");
                    int c2 = await db.Database.ExecuteSqlRawAsync("UPDATE Category SET IsLastNode = 1 WHERE Id NOT IN (SELECT ParentId From Category)");
                    int total = c1 + c2;
                    TempData["msg"] = $"عملیات موفقیت آمیز بود. تعداد {total} سطر ویرایش شد |success";
                    return RedirectToAction("Category", new { parent = c.ParentId });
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
            return Redirect(Request.Headers["Referer"].ToString());
        }
        #endregion

        #region Attr
        [HttpGet]
        [Route("{controller:slugify}/{action:slugify}/{catId?}")]
        public async Task<IActionResult> ShowAttr(int? catId)
        {
            if (!catId.HasValue)
            {
                return NotFound();
            }
            ViewData["CatDetail"] = await db.Category.AsNoTracking().SingleOrDefaultAsync(a => a.Id.Equals(catId.Value));
            return View(await db.Attr.Where(a => a.CategoryId.Equals(catId.Value)).AsNoTracking().OrderBy(a => a.Sort).ToListAsync());
        }

        [HttpPost]
        public async Task<IActionResult> CreateAttr(Attr a)
        {
            if (ModelState.IsValid)
            {
                if (await db.Attr.AnyAsync(b => b.CategoryId.Equals(a.CategoryId) && b.Sort.Equals(a.Sort)))
                {
                    TempData["msg"] = $"ترتیب انتخابی شما به شماره {a.Sort} قبلا ثبت شده است. |danger";
                    return Redirect(Request.Headers["Referer"].ToString());
                }
                db.Add(a);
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
            return Redirect(Request.Headers["Referer"].ToString());
        }

        [HttpGet]
        public IActionResult EditAttr(int id)
        {
            return PartialView("~/Views/Admin/Edit/ShowAttr.cshtml", db.Attr.AsNoTracking().SingleOrDefault(a => a.Id.Equals(id)));
        }

        [HttpPost]
        public async Task<IActionResult> EditAttr(Attr a)
        {
            if (ModelState.IsValid)
            {
                var attr = await db.Attr.FindAsync(a.Id);
                if (attr == null)
                {
                    return NotFound();
                }
                attr.Title = a.Title;
                attr.Filter = a.Filter;
                attr.Sort = a.Sort;

                if (await db.Attr.Where(b => b.CategoryId.Equals(attr.CategoryId) && b.Sort.Equals(attr.Sort) && !b.Id.Equals(attr.Id)).AnyAsync())
                {
                    TempData["msg"] = $"ترتیب انتخابی شما به شماره {a.Sort} قبلا ثبت شده است. |danger";
                    return Redirect(Request.Headers["Referer"].ToString());
                }

                db.Update(attr);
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
            return Redirect(Request.Headers["Referer"].ToString());
        }

        [HttpPost]
        public async Task<IActionResult> DeleteAttr(int id)
        {
            var i = await db.Attr.FindAsync(id);
            if (i == null)
            {
                return NotFound();
            }
            db.Remove(i);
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
        #endregion

        #region AttrValue
        [HttpGet]
        [Route("{controller:slugify}/{action:slugify}/{attrId?}")]
        public async Task<IActionResult> AttrValue(int? attrId)
        {
            if (attrId == null)
            {
                return NotFound();
            }
            db.ChangeTracker.LazyLoadingEnabled = false;
            ViewData["attrInfo"] = await db.Attr.Where(a => a.Id.Equals(attrId)).AsNoTracking().SingleOrDefaultAsync();
            return View(await db.AttrValue.Where(a => a.AttrId.Equals(attrId.Value)).AsNoTracking().OrderBy(a => a.Sort).ToListAsync());
        }

        [HttpPost]
        public async Task<IActionResult> CreateAttrValue(AttrValue a)
        {
            if (ModelState.IsValid)
            {
                if (await db.AttrValue.AnyAsync(b => b.Sort.Equals(a.Sort) && b.AttrId.Equals(a.AttrId)))
                {
                    TempData["msg"] = "ترتیب نمایش مورد نظر شما تکراری می باشد. |danger";
                    return RedirectToAction("AttrValue", new { attrId = a.AttrId });
                }
                await db.AttrValue.AddAsync(a);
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
            return RedirectToAction("AttrValue", new { attrId = a.AttrId });
        }

        [HttpGet]
        public IActionResult EditAttrValue(int id)
        {
            var data = db.AttrValue.Where(a => a.Id.Equals(id)).AsNoTracking().SingleOrDefault();
            return PartialView("~/Views/Admin/Edit/AttrValue.cshtml", data);
        }

        [HttpPost]
        public async Task<IActionResult> EditAttrValue(AttrValue a)
        {
            if (ModelState.IsValid)
            {
                var attrVal = await db.AttrValue.FindAsync(a.Id);
                if (attrVal == null)
                {
                    return NotFound();
                }
                if (await db.AttrValue.AnyAsync(b => b.Sort.Equals(a.Sort) && b.AttrId.Equals(a.AttrId) && !b.Id.Equals(a.Id)))
                {
                    TempData["msg"] = "ترتیب نمایش مورد نظر شما تکراری می باشد. |danger";
                    return RedirectToAction("AttrValue", new { attrId = a.AttrId });
                }
                attrVal.Value = a.Value;
                attrVal.Sort = a.Sort;
                db.Update(attrVal);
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
            return RedirectToAction("AttrValue", new { attrId = a.AttrId });
        }
        #endregion

        #region Product
        [HttpGet]
        public async Task<IActionResult> Product(int? p, int? categoryId)
        {
            var data = db.Product.AsQueryable();

            if (categoryId.HasValue)
                data = data.Where(a => a.CategoryId.Equals(categoryId.Value));

            var pageNum = p ?? 1;
            var onePageOfData = await data.OrderByDescending(a => a.LastUpdate).ToPagedListAsync(pageNum, 15);
            ViewBag.data = onePageOfData;
            ViewBag.categoryId = categoryId;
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
                case "discountRange":
                    if (param1.HasValue && param2.HasValue)
                    {
                        if (param1.Value < param2.Value)
                        {
                            //var q = await db.ProductVariant.AsNoTracking().Where(a => a.Discount >= param1.Value && a.Discount <= param2.Value).Select(a => a.ProductId).ToListAsync();
                            var q = from a in db.Product
                                    join b in db.ProductVariant on a.Id equals b.ProductId
                                    where b.Discount >= param1.Value && b.Discount <= param2.Value
                                    select a;
                            data = q.Distinct();
                            break;
                        }
                    }
                    data = data.Where(a => a.Id.Equals(-1));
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

        [HttpGet]
        public async Task<IActionResult> CreateProduct()
        {
            var related = await db.ProductRelated.AsNoTracking().Where(a => a.Status).OrderBy(a => a.Title).ToListAsync();
            if (!related.Any())
            {
                TempData["msg"] = "برای درج محصول ابتدا باید حداقل یک تگ محصول مرتبط فعال ثبت نمائید. |primary";
                return RedirectToAction("ProductRelated");
            }
            ViewData["Related"] = related;

            ViewData["Brand"] = await db.Brand.AsNoTracking().Where(a => a.Status).OrderBy(a => a.Title).ToListAsync();

            var categories = await db.Category.AsNoTracking().Where(a => a.IsLastNode.Equals(true) && a.IsActive.Equals(true)).ToListAsync();
            var parents = await db.Category.AsNoTracking().Where(a => categories.Select(b => b.ParentId).Contains(a.Id)).ToListAsync();
            categories.AddRange(parents);
            ViewData["Category"] = categories;

            return View("~/Views/Admin/Create/Product.cshtml");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateProduct(Product p)
        {
            if (ModelState.IsValid)
            {
                p.LastUpdate = DateTime.Now;
                db.Add(p);
                try
                {
                    if (p.ProductRelatedId.Equals(0))
                    {
                        p.ProductRelatedId = null;
                    }

                    await db.SaveChangesAsync();

                    string shortLink = _linkTools.GenerateShortLink(5, ShortLinkType.Product);
                    db.Add(new ShortLink
                    {
                        ItemId = p.Id,
                        ShortKey = shortLink,
                        Type = (byte)ShortLinkType.Product
                    });

                    await db.SaveChangesAsync();
                    TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                    return RedirectToAction("Product");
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
        public async Task<IActionResult> EditProduct(int? id)
        {
            if (!id.HasValue)
            {
                return NotFound();
            }

            var product = await db.Product.Where(a => a.Id.Equals(id)).AsNoTracking().SingleOrDefaultAsync();

            if (product != null)
            {
                var related = await db.ProductRelated.AsNoTracking().Where(a => a.Status).OrderBy(a => a.Title).ToListAsync();
                if (!related.Any())
                {
                    TempData["msg"] = "برای درج محصول ابتدا باید حداقل یک تگ محصول مرتبط فعال ثبت نمائید. |primary";
                    return RedirectToAction("ProductRelated");
                }
                ViewData["Related"] = related;

                ViewData["Brand"] = await db.Brand.AsNoTracking().Where(a => a.Status).OrderBy(a => a.Title).ToListAsync();

                var categories = await db.Category.AsNoTracking().Where(a => a.IsLastNode.Equals(true) && a.IsActive.Equals(true)).ToListAsync();
                var parents = await db.Category.AsNoTracking().Where(a => categories.Select(b => b.ParentId).Contains(a.Id)).ToListAsync();
                categories.AddRange(parents);
                ViewData["Category"] = categories;

                return View("~/Views/Admin/Edit/Product.cshtml", product);
            }
            else
            {
                return NotFound();
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProduct(Product p)
        {
            if (await db.Product.AsNoTracking().AnyAsync(a => a.Title.Equals(p.Title) && a.Subtitle.Equals(p.Subtitle) && !a.Id.Equals(p.Id)))
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. جزئیات: این محصول تکراری است. |danger";
                return RedirectToAction("Product");
            }

            if (ModelState.IsValid)
            {
                var prd = await db.Product.FindAsync(p.Id);

                if (!string.IsNullOrEmpty(prd.Picture))
                {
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
                            return RedirectToAction("Product");
                        }

                    }
                }
                else
                {
                    prd.Title = p.Title;
                }

                prd.LastUpdate = DateTime.Now;
                prd.CategoryId = p.CategoryId;
                prd.Introduction = p.Introduction;
                prd.Subtitle = p.Subtitle;
                prd.MetaDesc = p.MetaDesc;
                prd.CategoryId = p.CategoryId;
                prd.BrandId = p.BrandId;
                prd.IndexMeta = p.IndexMeta;

                if (p.ProductRelatedId.Equals(0))
                    prd.ProductRelatedId = null;
                else
                    prd.ProductRelatedId = p.ProductRelatedId;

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
        public async Task<JsonResult> GetProductTags(int id)
        {
            var currentTags = await db.ProductTag.Where(a => a.ProductId.Equals(id)).Select(a => new GetProductTagsVM { ProductTagId = a.Id, TagId = a.Tag.Id, TagName = a.Tag.Name }).ToListAsync();

            var allTags = await db.Tag.Where(a => a.Type.Equals((byte)TagType.Product) && !currentTags.Select(a => a.TagId).Contains(a.Id)).OrderByDescending(a => a.Id).ToListAsync();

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
        #endregion

        #region ProductRelated
        [HttpGet]
        public async Task<IActionResult> ProductRelated(int? p)
        {
            var pageNum = p ?? 1;
            var onePageOfData = await db.ProductRelated.OrderByDescending(a => a.Title).ToPagedListAsync(pageNum, 15);
            ViewBag.data = onePageOfData;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ProductRelated(ProductRelated p)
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
            return Redirect(Request.Headers["Referer"].ToString());
        }

        [HttpGet]
        public async Task<PartialViewResult> EditProductRelated(int id)
        {
            return PartialView("~/Views/Admin/Edit/ProductRelated.cshtml", await db.ProductRelated.FindAsync(id));
        }

        [HttpPost]
        public async Task<IActionResult> EditProductRelated(ProductRelated p)
        {
            if (ModelState.IsValid)
            {
                var i = await db.ProductRelated.FindAsync(p.Id);

                i.Status = p.Status;
                i.Title = p.Title;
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
            return Redirect(Request.Headers["Referer"].ToString());
        }
        #endregion

        #region ProductVariant
        public async Task<IActionResult> ProductVariant(int? id)
        {
            if (!id.HasValue)
            {
                return NotFound();
            }
            ViewData["ProductDetail"] = await db.Product.FindAsync(id.Value);
            return View(await db.ProductVariant.Where(a => a.ProductId.Equals(id.Value)).OrderBy(a => a.Sort).ToListAsync());
        }

        [HttpGet]
        public async Task<PartialViewResult> CreateProductVariant(int productId)
        {
            ViewBag.productId = productId;
            ViewData["Size"] = await db.Size.Where(a => a.Status).OrderBy(a => a.Title).ToListAsync();
            return PartialView("~/Views/Admin/Create/ProductVariant.cshtml");
        }

        [HttpPost]
        public async Task<IActionResult> CreateProductVariant(ProductVariants p)
        {
            if (ModelState.IsValid)
            {
                if (await db.ProductVariant.AnyAsync(a => a.Sort.Equals(p.Sort) && a.ProductId.Equals(p.ProductId)))
                {
                    TempData["msg"] = "عملیات با خطا مواجه شد. ترتیب وارد شده شما تکراری است. |danger";
                    return Redirect(Request.Headers["Referer"].ToString());
                }

                if (await db.ProductVariant.AnyAsync(a => a.SizeId.Equals(p.SizeId) && a.ProductId.Equals(p.ProductId)))
                {
                    TempData["msg"] = "عملیات با خطا مواجه شد. این ابعاد قبلا برای محصول مورد نظر شما ثبت شده است. |danger";
                    return Redirect(Request.Headers["Referer"].ToString());
                }

                if (p.Discount > 0)
                    p.DiscountedPrice = p.Price - _calculator.CalcDiscount(p.Price, p.Discount);
                else
                    p.DiscountedPrice = p.Price;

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
            return Redirect(Request.Headers["Referer"].ToString());
        }

        [HttpGet]
        public async Task<PartialViewResult> EditProductVariant(int id)
        {
            ViewData["Size"] = await db.Size.Where(a => a.Status).OrderBy(a => a.Title).ToListAsync();
            return PartialView("~/Views/Admin/Edit/ProductVariant.cshtml", await db.ProductVariant.FindAsync(id));
        }

        [HttpPost]
        public async Task<IActionResult> EditProductVariant(ProductVariants p)
        {
            if (ModelState.IsValid)
            {
                if (await db.ProductVariant.AnyAsync(a => a.Sort.Equals(p.Sort) && a.ProductId.Equals(p.ProductId) && !a.Id.Equals(p.Id)))
                {
                    TempData["msg"] = "عملیات با خطا مواجه شد. ترتیب وارد شده شما تکراری است. |danger";
                    return Redirect(Request.Headers["Referer"].ToString());
                }

                if (await db.ProductVariant.AnyAsync(a => a.SizeId.Equals(p.SizeId) && a.ProductId.Equals(p.ProductId) && !a.Id.Equals(p.Id)))
                {
                    TempData["msg"] = "عملیات با خطا مواجه شد. این ابعاد قبلا برای محصول مورد نظر شما ثبت شده است. |danger";
                    return Redirect(Request.Headers["Referer"].ToString());
                }

                var item = await db.ProductVariant.FindAsync(p.Id);
                item.Discount = p.Discount;
                item.Price = p.Price;
                item.SizeId = p.SizeId;
                item.Stock = p.Stock;
                item.Sort = p.Sort;

                if (p.Discount > 0)
                    p.DiscountedPrice = p.Price - _calculator.CalcDiscount(p.Price, p.Discount);
                else
                    p.DiscountedPrice = p.Price;

                item.DiscountedPrice = p.DiscountedPrice;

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
        #endregion

        #region Size
        [HttpGet]
        public async Task<IActionResult> Size()
        {
            return View(await db.Size.AsNoTracking().OrderBy(a => a.Title).ToListAsync());
        }

        [HttpPost]
        public async Task<IActionResult> Size(Data.Size s)
        {
            if (ModelState.IsValid)
            {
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
            return Redirect(Request.Headers["Referer"].ToString());
        }

        [HttpGet]
        public async Task<PartialViewResult> EditSize(int id)
        {
            return PartialView("~/Views/Admin/Edit/Size.cshtml", await db.Size.FindAsync(id));
        }

        [HttpPost]
        public async Task<IActionResult> EditSize(Data.Size s)
        {
            if (ModelState.IsValid)
            {
                var i = await db.Size.FindAsync(s.Id);

                i.Status = s.Status;
                i.Title = s.Title;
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
            return Redirect(Request.Headers["Referer"].ToString());
        }
        #endregion

        #region ProductGallery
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
            var validTypes = new string[] { "image/jpeg", "image/png" };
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
                var x = img.Resize(240, 240, true);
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
                    var fileName = Path.GetRandomFileName() + Path.GetExtension(image.FileName).ToLower();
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
                        db.Update(p);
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
        #endregion

        #region ProductAttr
        [HttpGet]
        public async Task<IActionResult> ProductAttr(int? id)
        {
            if (!id.HasValue)
            {
                return NotFound();
            }
            var product = await db.Product.AsNoTracking().SingleOrDefaultAsync(a => a.Id.Equals(id.Value));
            ViewData["productAttr"] = await db.ProductAttr.AsNoTracking().Where(a => a.ProductId.Equals(id.Value)).ToListAsync();
            ViewData["productId"] = id;
            ViewData["productTitle"] = product.Title;

            var category = await db.Category.AsNoTracking().SingleAsync(a => a.Id.Equals(product.CategoryId));
            var node = category.NodeLevel;
            var parent = category.ParentId;
            var catId = category.Id;
            while (node > 1)
            {
                var c = await db.Category.AsNoTracking().SingleAsync(a => a.Id.Equals(parent));
                node = c.NodeLevel;
                parent = c.ParentId;
                catId = c.Id;
            }

            var data = await db.Attr.Where(a => a.CategoryId.Equals(catId)).ToListAsync();
            return View(data);
        }

        [HttpPost]
        public async Task<IActionResult> ProductAttr(string[] Value)
        {
            bool err = false;
            foreach (var item in Value)
            {
                if (item == "0")
                {
                    err = true;
                }
                else
                {
                    string[] i = item.Split('-');
                    int id = Convert.ToInt32(i[0]);
                    int attrId = Convert.ToInt32(i[1]);
                    int productId = Convert.ToInt32(i[2]);
                    int valueId = Convert.ToInt32(i[3]);
                    if (id == 0)
                    {
                        var p = new ProductAttr
                        {
                            AttrId = attrId,
                            ProductId = productId,
                            ValueId = valueId
                        };
                        await db.AddAsync(p);
                    }
                    else
                    {
                        var p = await db.ProductAttr.FindAsync(id);
                        p.ValueId = valueId;
                        db.ProductAttr.Update(p);
                    }
                }
                try
                {
                    await db.SaveChangesAsync();
                    if (err)
                    {
                        TempData["msg"] = "یک یا چند مورد از مقادیر انتخاب نشده است. لطفا آن ها را انتخاب و دوباره ارسال کنید. |warning";
                    }
                    else
                    {
                        TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                    }
                }
                catch (DbUpdateException e)
                {
                    TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                }
            }
            return Redirect(Request.Headers["Referer"].ToString());
        }
        #endregion

        #region Brand
        [HttpGet]
        public async Task<IActionResult> Brand()
        {
            return View(await db.Brand.AsNoTracking().OrderBy(a => a.Title).ToListAsync());
        }

        [HttpGet]
        public ViewResult CreateBrand()
        {
            return View("~/Views/Admin/Create/Brand.cshtml");
        }

        [HttpPost]
        public async Task<IActionResult> CreateBrand(Brand b, IFormFile img)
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

                    if (!Directory.Exists(Path.Combine(_environment.WebRootPath, "img\\brand")))
                    {
                        Directory.CreateDirectory(Path.Combine(_environment.WebRootPath, "img\\brand"));
                    }

                    string name = Path.GetRandomFileName();
                    string ext = Path.GetExtension(img.FileName).ToLower();
                    var fileName = name + ext;
                    var path = Path.Combine(_environment.WebRootPath, "img\\brand", fileName);

                    using (var stream = new FileStream(path, FileMode.Create))
                    {
                        await img.CopyToAsync(stream);
                    }
                    b.Picture = fileName;
                }
                db.Add(b);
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
            return RedirectToAction("Brand");
        }

        [HttpGet]
        public async Task<IActionResult> EditBrand(int id)
        {
            return View("~/Views/Admin/Edit/Brand.cshtml", await db.Brand.FindAsync(id));
        }

        [HttpPost]
        public async Task<IActionResult> EditBrand(Brand b, IFormFile img)
        {
            if (ModelState.IsValid)
            {
                var i = await db.Brand.FindAsync(b.Id);

                i.Status = b.Status;
                i.Title = b.Title;
                i.Introduction = b.Introduction;
                i.MetaDesc = b.MetaDesc;

                if (img != null)
                {
                    var validTypes = new string[] { "image/jpeg", "image/png", "image/webp" };
                    if (!validTypes.Contains(img.ContentType))
                    {
                        TempData["msg"] = "فرمت فایل ارسالی مجاز نیست. |danger";
                        return Redirect(Request.Headers["Referer"].ToString());
                    }

                    if (!Directory.Exists(Path.Combine(_environment.WebRootPath, "img\\brand")))
                    {
                        Directory.CreateDirectory(Path.Combine(_environment.WebRootPath, "img\\brand"));
                    }
                    if (!string.IsNullOrEmpty(i.Picture))
                    {
                        if (System.IO.File.Exists(Path.Combine(_environment.WebRootPath, "img\\brand", i.Picture)))
                        {
                            try
                            {
                                System.IO.File.Delete(Path.Combine(_environment.WebRootPath, "img\\brand", i.Picture));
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
                    var path = Path.Combine(_environment.WebRootPath, "img\\brand", fileName);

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
            return RedirectToAction("Brand");
        }
        #endregion

        #region Order
        [HttpGet]
        public async Task<IActionResult> Order(byte? status, int? pageNumber)
        {
            if (!status.HasValue)
            {
                return BadRequest();
            }
            var data = db.Order.Where(a => a.Status.Equals(status.Value)).OrderBy(a => a.PaymentDate.Value);
            var pageNum = pageNumber ?? 1;
            var onePageOfData = await data.ToPagedListAsync(pageNum, 15);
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
                        var prdVariant = await db.ProductVariant.AsNoTracking().SingleAsync(a => a.Id.Equals(item.VariantId));
                        prdVariant.SalesCount += item.Quantity;
                        db.Update(prdVariant);
                    }
                    order.Status = (byte)OrderStatus.Proccessing;
                    db.Update(order);
                    try
                    {
                        await db.SaveChangesAsync();
                        var res = await _smsSender.SendPattern(order.ApplicationUser.PhoneNumber, $"{order.Number}|{order.ApplicationUser.Firstname} {order.ApplicationUser.Lastname}", "order1");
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
                        var res = await _smsSender.SendPattern(order.ApplicationUser.PhoneNumber, $"{order.Number}|{order.ApplicationUser.Firstname} {order.ApplicationUser.Lastname}", "order2");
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

        public async Task<IActionResult> PendingOrders(int? pageNumber)
        {
            var data = db.Order.Where(a => a.Status.Equals((byte)OrderStatus.Initial));
            var pageNum = pageNumber ?? 1;
            var onePageOfData = await data.OrderBy(a => a.LastUpdate).ToPagedListAsync(pageNum, 10);
            ViewBag.data = onePageOfData;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeletePendingOrders()
        {
            var orders = await db.Order.Where(a => a.Status.Equals((byte)OrderStatus.Initial) && a.LastUpdate < DateTime.Now.AddDays(-30)).ToListAsync();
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
                        i = db.Order.Where(a => a.UserId.Equals(user.Id) && a.Status >= (byte)OrderStatus.PaymentDone);
                    }
                    else
                    {
                        i = db.Order.Where(a => a.Id.Equals("1"));
                    }
                }
                else
                {
                    i = db.Order.Where(a => a.Number.Contains(param) && a.Status >= (byte)OrderStatus.PaymentDone);
                }
                var pageNum = pageNumber ?? 1;
                var onePageOfData = await i.OrderByDescending(a => a.PaymentDate.Value).ToPagedListAsync(pageNum, 15);
                ViewBag.data = onePageOfData;
                ViewBag.param = param;
                ViewBag.filterBy = filterBy;
            }
            return PartialView("_Search");
        }
        #endregion

        #region MainSlider
        [HttpGet]
        public async Task<IActionResult> Slider()
        {
            return View(await db.MainSlider.AsNoTracking().OrderBy(a => a.Sort).ToListAsync());
        }

        [HttpPost]
        public async Task<IActionResult> Slider(MainSlider m, IFormFile picture, IFormFile pictureSm)
        {
            if (!ModelState.IsValid)
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. لطفا مقادیر فرم را بررسی و دوباره ارسال کنید. |danger";
                return Redirect(Request.Headers["Referer"].ToString());
            }
            if (picture == null)
            {
                TempData["msg"] = "لطفا یک تصویر انتخاب کنید |danger";
                return Redirect(Request.Headers["Referer"].ToString());
            }
            if (pictureSm == null)
            {
                TempData["msg"] = "لطفا یک تصویر موبایل انتخاب کنید |danger";
                return Redirect(Request.Headers["Referer"].ToString());
            }

            if (picture.Length > 512000)
            {
                TempData["msg"] = "آخرین حجم مجاز برای این تصویر 512 کیلوبایت است |danger";
                return Redirect(Request.Headers["Referer"].ToString());
            }
            if (pictureSm.Length > 512000)
            {
                TempData["msg"] = "آخرین حجم مجاز برای این تصویر موبایل 512 کیلوبایت است |danger";
                return Redirect(Request.Headers["Referer"].ToString());
            }

            var validTypes = new string[] { "image/jpeg", "image/png", "image/webp" };

            if (!validTypes.Contains(picture.ContentType))
            {
                TempData["msg"] = "فرمت قایل ارسالی مجاز نیست. |danger";
                return Redirect(Request.Headers["Referer"].ToString());
            }
            if (!validTypes.Contains(pictureSm.ContentType))
            {
                TempData["msg"] = "فرمت فایل ارسالی برای موبایل مجاز نیست. |danger";
                return Redirect(Request.Headers["Referer"].ToString());
            }


            var fileName = Path.GetRandomFileName() + Path.GetExtension(picture.FileName).ToLower();
            var path = Path.Combine(_environment.WebRootPath, "img\\slider", fileName);

            var fileNameSm = Path.GetRandomFileName() + Path.GetExtension(pictureSm.FileName).ToLower();
            var pathSm = Path.Combine(_environment.WebRootPath, "img\\slider", fileNameSm);

            if (!Directory.Exists(Path.Combine(_environment.WebRootPath, "img\\slider")))
            {
                Directory.CreateDirectory(Path.Combine(_environment.WebRootPath, "img\\slider"));
            }

            using (var stream = new FileStream(path, FileMode.Create))
            {
                await picture.CopyToAsync(stream);
            }
            using (var stream = new FileStream(pathSm, FileMode.Create))
            {
                await pictureSm.CopyToAsync(stream);
            }

            try
            {
                m.Image = fileName;
                m.ImageSm = fileNameSm;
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
            return RedirectToAction("Slider");
        }

        [HttpPost]
        public async Task<JsonResult> EditSlider(MainSlider m, int? newExpire)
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
                    await db.SaveChangesAsync();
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

        public async Task<JsonResult> RemoveSlide(int id)
        {
            string msg;
            string stat;
            var i = await db.MainSlider.FindAsync(id);
            if (i != null)
            {
                db.Remove(i);
                try
                {
                    await db.SaveChangesAsync();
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
                var pathSm = Path.Combine(_environment.WebRootPath, "img\\slider", i.ImageSm);
                FileInfo fi = new FileInfo(path);
                FileInfo fiSm = new FileInfo(pathSm);
                try
                {
                    fi.Delete();
                    fiSm.Delete();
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
        public async Task<JsonResult> EditSliderImage(IFormFile image, int id)
        {
            string stat;
            string msg;
            if (image != null)
            {
                if (image.Length <= 512000)
                {
                    if (image.ContentType == "image/jpeg" || image.ContentType == "image/png" || image.ContentType == "image/webp")
                    {
                        var i = await db.MainSlider.FindAsync(id);

                        var path = Path.Combine(_environment.WebRootPath, "img\\slider", i.Image);
                        if (System.IO.File.Exists(path))
                        {
                            try
                            {
                                System.IO.File.Delete(path);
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
                            await db.SaveChangesAsync();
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

        [HttpPost]
        public async Task<JsonResult> EditSliderImageSm(IFormFile image, int id)
        {
            string stat;
            string msg;
            if (image != null)
            {
                if (image.Length <= 512000)
                {
                    if (image.ContentType == "image/jpeg" || image.ContentType == "image/png" || image.ContentType == "image/webp")
                    {
                        var i = await db.MainSlider.FindAsync(id);

                        var path = Path.Combine(_environment.WebRootPath, "img\\slider", i.ImageSm);
                        if (System.IO.File.Exists(path))
                        {
                            try
                            {
                                System.IO.File.Delete(path);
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
                            i.ImageSm = fileName;
                            db.Update(i);
                            await db.SaveChangesAsync();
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
        #endregion

        #region FeedbackSlider
        [HttpGet]
        public async Task<IActionResult> FeedbackSlider()
        {
            return View(await db.UsersFeedbackSlider.AsNoTracking().OrderBy(a => a.Sort).ToListAsync());
        }

        [HttpPost]
        public async Task<IActionResult> FeedbackSlider(UsersFeedbackSlider m, IFormFile image)
        {
            if (ModelState.IsValid)
            {
                if (image != null)
                {
                    if (image.Length <= 512000)
                    {
                        if (image.ContentType == "image/jpeg" || image.ContentType == "image/png" || image.ContentType == "image/webp")
                        {
                            var fileName = Path.GetRandomFileName() + Path.GetExtension(image.FileName).ToLower();
                            var path = Path.Combine(_environment.WebRootPath, "img\\slider", fileName);

                            if (!Directory.Exists(Path.Combine(_environment.WebRootPath, "img\\slider")))
                            {
                                Directory.CreateDirectory(Path.Combine(_environment.WebRootPath, "img\\slider"));
                            }

                            using (var stream = new FileStream(path, FileMode.Create))
                            {
                                await image.CopyToAsync(stream);
                            }
                            try
                            {
                                m.Picture = fileName;
                                db.Add(m);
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
            return RedirectToAction("FeedbackSlider");
        }

        [HttpPost]
        public async Task<JsonResult> EditFeedbackSlide(UsersFeedbackSlider m)
        {
            string msg;
            string stat;
            if (ModelState.IsValid)
            {
                db.Update(m);
                try
                {
                    await db.SaveChangesAsync();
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
            return Json(new { message = msg, status = stat });
        }

        public async Task<JsonResult> RemoveFeedbackSlide(int id)
        {
            string msg;
            string stat;
            var i = await db.UsersFeedbackSlider.FindAsync(id);
            if (i != null)
            {
                db.Remove(i);
                try
                {
                    await db.SaveChangesAsync();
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
                var path = Path.Combine(_environment.WebRootPath, "img\\slider", i.Picture);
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
        public async Task<JsonResult> EditFeedbackSlideImage(IFormFile image, int id)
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
                        var i = await db.UsersFeedbackSlider.FindAsync(id);
                        if (System.IO.File.Exists(path + i.Picture))
                        {
                            try
                            {
                                System.IO.File.Delete(path + i.Picture);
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
                            i.Picture = fileName;
                            db.Update(i);
                            await db.SaveChangesAsync();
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
        #endregion

        #region ChangePrice
        [HttpGet]
        public async Task<IActionResult> ChangePrice()
        {
            ViewData["Category"] = await db.Category.AsNoTracking().Where(a => a.ParentId.Equals(0)).OrderBy(a => a.Sort).ToListAsync();
            ViewData["Brand"] = await db.Brand.AsNoTracking().Where(a => a.Status).OrderBy(a => a.Title).ToListAsync();
            ViewData["Size"] = await db.Size.AsNoTracking().Where(a => a.Status).OrderBy(a => a.Title).ToListAsync();
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ChangePrice(int brand, int size, int attr, int attrVal)
        {
            var data = from a in db.ProductVariant
                       join b in db.Product on a.ProductId equals b.Id
                       join c in db.ProductAttr on b.Id equals c.ProductId
                       join d in db.Size on a.SizeId equals d.Id
                       where a.SizeId.Equals(size) && c.AttrId.Equals(attr) && c.ValueId.Equals(attrVal)
                       select new ChangeGroupPriceVM
                       {
                           BrandId = b.BrandId,
                           Discount = a.Discount,
                           Price = a.Price,
                           ProductId = b.Id,
                           SalesCount = a.SalesCount,
                           SizeTitle = d.Title,
                           Title = b.Title,
                           Stock = a.Stock
                       };

            if (brand > 0)
                data = data.Where(a => a.BrandId.Equals(brand));

            ViewBag.brand = brand;
            ViewBag.size = size;
            ViewBag.attr = attr;
            ViewBag.attrVal = attrVal;

            return PartialView("_ChangePrice", await data.AsNoTracking().ToListAsync());
        }

        [HttpPost]
        public async Task<IActionResult> SubmitChangePrice(int brand, int size, int attr, int attrVal, double amount, string type)
        {
            if (amount == 0)
            {
                TempData["msg"] = "میزان تغییر باید بزرگتر یا کوچکتر از صفر باشد. |danger";
                return RedirectToAction("ChangePrice");
            }

            if (type.Equals("percent") && (amount > 100 || amount < -100))
            {
                TempData["msg"] = "درصد تغییر مناسب نیست. |danger";
                return RedirectToAction("ChangePrice");
            }

            var data = from a in db.ProductVariant
                       join b in db.Product on a.ProductId equals b.Id
                       join c in db.ProductAttr on b.Id equals c.ProductId
                       join d in db.Size on a.SizeId equals d.Id
                       where a.SizeId.Equals(size) && c.AttrId.Equals(attr) && c.ValueId.Equals(attrVal)
                       select new { ProductVariant = a, Product = b };

            if (brand > 0)
                data = data.Where(a => a.Product.BrandId.Equals(brand));

            var list = await data.Select(a => a.ProductVariant).ToListAsync();

            foreach (var item in list)
            {
                if (type.Equals("percent"))
                {
                    var a = item.Price * amount / 100;
                    item.Price = Math.Round(item.Price + a, MidpointRounding.AwayFromZero);
                    var str = item.Price.ToString();
                    str = str[0..^3];
                    str += "000";
                    item.Price = Convert.ToDouble(str);
                }
                else
                {
                    item.Price += amount;
                }
            }

            db.UpdateRange(list.AsEnumerable());
            try
            {
                await db.SaveChangesAsync();
                TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
            }
            catch (Exception e)
            {
                throw e;
            }

            return RedirectToAction("ChangePrice");
        }

        [HttpPost]
        public async Task<JsonResult> CategoryAttrJson(int categoryId)
        {
            var data = await db.Attr.AsNoTracking().Where(a => a.CategoryId.Equals(categoryId)).Select(a => new { a.Id, a.Title }).ToListAsync();
            return Json(data);
        }

        [HttpPost]
        public async Task<JsonResult> AttrValueJson(int attrId)
        {
            var data = await db.AttrValue.AsNoTracking().Where(a => a.AttrId.Equals(attrId)).Select(a => new { a.Id, a.Value }).ToListAsync();
            return Json(data);
        }
        #endregion

        #region Contact Us
        [HttpGet]
        public async Task<IActionResult> Contact(int? pageNumber)
        {
            var pageNum = pageNumber ?? 1;
            var onePageOfData = await db.ContactUs.OrderByDescending(a => a.CreateDate).ToPagedListAsync(pageNum, 10);
            ViewBag.data = onePageOfData;

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> DeleteContact(int contactId)
        {
            var userContact = await db.ContactUs.FindAsync(contactId);
            if (userContact != null)
            {
                db.ContactUs.Remove(userContact);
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
                return NotFound();
            }

            return RedirectToAction("Contact");
        }

        [HttpPost]
        public async Task<JsonResult> CheckMessages(int contactId)
        {
            var userContact = await db.ContactUs.FindAsync(contactId);
            userContact.IsRead = true;
            db.Update(userContact);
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

        [HttpGet]
        public async Task<IActionResult> ShowMessageContact(int contactId)
        {
            var userContact = await db.ContactUs.FindAsync(contactId);

            return PartialView("_Contact", userContact);
        }

        #endregion

        #region Comment
        [HttpGet]
        public async Task<IActionResult> Comment(int? pageNumber, string type)
        {
            if (string.IsNullOrWhiteSpace(type))
                return BadRequest("type parameter is null");

            var data = db.Comment.AsQueryable();

            if (type.Equals("unconfirmed"))
                data = data.Where(a => !a.IsConfirmed);
            else
                data = data.Where(a => a.IsConfirmed);

            var pageNum = pageNumber ?? 1;
            var onePageOfData = await data.OrderByDescending(a => a.Date).ToPagedListAsync(pageNum, 15);
            ViewBag.data = onePageOfData;
            ViewBag.type = type;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Comment(Comment i)
        {
            var c = await db.Comment.FindAsync(i.Id);
            if (c != null)
            {
                c.IsConfirmed = i.IsConfirmed;
                c.Text = i.Text;
                c.Title = i.Title;
                db.Update(c);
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

        [HttpPost]
        public async Task<PartialViewResult> CommentDetail(int id)
        {
            return PartialView("_CommentDetail", await db.Comment.FindAsync(id));
        }

        [HttpPost]
        public async Task<IActionResult> DeleteComment(int id)
        {
            var item = await db.Comment.FindAsync(id);
            if (item != null)
            {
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
            }
            else
            {
                return NotFound();
            }
            return Redirect(Request.Headers["Referer"].ToString());
        }
        #endregion

        #region PromotionCode
        [HttpGet]
        public async Task<IActionResult> PromotionCode(int? pageNumber)
        {
            var pageNum = pageNumber ?? 1;
            var onePageOfData = await db.PromotionCode.AsNoTracking().OrderByDescending(a => a.Id).ToPagedListAsync(pageNum, 15);
            ViewBag.data = onePageOfData;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> PromotionCode(PromotionCode p, string dateString)
        {
            if (ModelState.IsValid)
            {
                p.Code = p.Code.ToLower();

                if (p.Amount <= 0)
                {
                    TempData["msg"] = "عملیات با خطا مواجه شد. مقدار تخفیف نمیتواند کمتر از عدد 1 باشد. |danger";
                    return Redirect(Request.Headers["Referer"].ToString());
                }
                if (p.Type.Equals((byte)PromoCodeType.Percent) && p.Amount > 100)
                {
                    TempData["msg"] = "عملیات با خطا مواجه شد. درصد تخفیف نمیتواند بیشتر از 100 باشد. |danger";
                    return Redirect(Request.Headers["Referer"].ToString());
                }
                if (await db.PromotionCode.AnyAsync(a => a.Code.Equals(p.Code) && a.ExpireDate > DateTime.Now))
                {
                    TempData["msg"] = "عملیات با خطا مواجه شد. کد وارد شده تکراری است. |danger";
                    return Redirect(Request.Headers["Referer"].ToString());
                }

                string[] date = dateString.PersianToEnglish().Split('/');
                p.ExpireDate = new PersianDateTime(Convert.ToInt32(date[0]), Convert.ToInt32(date[1]), Convert.ToInt32(date[2])).ToDateTime();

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
            return Redirect(Request.Headers["Referer"].ToString());
        }

        [HttpGet]
        public async Task<PartialViewResult> EditPromotionCode(int id)
        {
            return PartialView("~/Views/Admin/Edit/PromotionCode.cshtml", await db.PromotionCode.FindAsync(id));
        }

        [HttpPost]
        public async Task<IActionResult> EditPromotionCode(PromotionCode p, string dateString)
        {
            if (ModelState.IsValid)
            {
                p.Code = p.Code.ToLower();

                if (p.Amount <= 0)
                {
                    TempData["msg"] = "عملیات با خطا مواجه شد. مقدار تخفیف نمیتواند کمتر از عدد 1 باشد. |danger";
                    return Redirect(Request.Headers["Referer"].ToString());
                }
                if (p.Type.Equals((byte)PromoCodeType.Percent) && p.Amount > 100)
                {
                    TempData["msg"] = "عملیات با خطا مواجه شد. درصد تخفیف نمیتواند بیشتر از 100 باشد. |danger";
                    return Redirect(Request.Headers["Referer"].ToString());
                }
                if (await db.PromotionCode.AnyAsync(a => !a.Id.Equals(p.Id) && a.Code.Equals(p.Code) && a.ExpireDate > DateTime.Now))
                {
                    TempData["msg"] = "عملیات با خطا مواجه شد. کد وارد شده تکراری است. |danger";
                    return Redirect(Request.Headers["Referer"].ToString());
                }

                var i = await db.PromotionCode.FindAsync(p.Id);

                string[] date = dateString.PersianToEnglish().Split('/');
                i.ExpireDate = new PersianDateTime(Convert.ToInt32(date[0]), Convert.ToInt32(date[1]), Convert.ToInt32(date[2])).ToDateTime();

                i.Title = p.Title;
                i.Code = p.Code;
                i.Amount = p.Amount;
                i.CartMaximum = p.CartMaximum;
                i.CartMinimum = p.CartMinimum;
                i.Type = p.Type;
                i.Status = p.Status;
                i.IsActiveForDiscounts = p.IsActiveForDiscounts;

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
            return Redirect(Request.Headers["Referer"].ToString());
        }
        #endregion

        #region Complaint
        [HttpGet]
        public async Task<IActionResult> Complaint(int? pageNumber)
        {
            var pageNum = pageNumber ?? 1;
            var onePageOfData = await db.Complaint.OrderByDescending(a => a.CreateDate).ToPagedListAsync(pageNum, 15);
            ViewBag.data = onePageOfData;

            return View();
        }

        [HttpPost]
        public async Task<JsonResult> CheckComplaint(int id)
        {
            var item = await db.Complaint.FindAsync(id);
            item.IsRead = true;
            db.Update(item);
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

        [HttpGet]
        public async Task<IActionResult> ComplaintInfo(int id)
        {
            return PartialView("_Complaint", await db.Complaint.FindAsync(id));
        }

        [HttpPost]
        public async Task<IActionResult> DeleteComplaint(int id)
        {
            var item = await db.Complaint.FindAsync(id);
            if (item != null)
            {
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
            }
            else
            {
                return NotFound();
            }

            return RedirectToAction("Complaint");
        }
        #endregion
    }
}
