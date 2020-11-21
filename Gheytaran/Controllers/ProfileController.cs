using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.Encodings.Web;
using System.Threading.Tasks;
using Gheytaran.Data;
using Gheytaran.Models;
using Helpers;
using MD.PersianDateTime.Standard;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using reCAPTCHA.AspNetCore;
using reCAPTCHA.AspNetCore.Attributes;
using ResizeImageASPNETCore;
using X.PagedList;

namespace Gheytaran.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private readonly ApplicationDbContext db;
        private readonly IMemoryCache _memoryCache;
        private readonly SMSSender _smsSender;
        private readonly IEmailSender _emailSender;
        private readonly IRecaptchaService _recaptcha;
        private readonly IWebHostEnvironment _environment;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;

        public ProfileController(
            ApplicationDbContext context,
            IMemoryCache memoryCache,
            SMSSender smsSender,
            IEmailSender emailSender,
            IRecaptchaService recaptcha,
            IWebHostEnvironment environment,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager)
        {
            db = context;
            _memoryCache = memoryCache;
            _recaptcha = recaptcha;
            _smsSender = smsSender;
            _emailSender = emailSender;
            _environment = environment;
            _userManager = userManager;
            _signInManager = signInManager;
        }

        #region Authentication
        public async Task<IActionResult> Logout(string returnUrl = null)
        {
            HttpContext.Request.Cookies.TryGetValue("parsmvcBasket", out string cookie);
            if (!string.IsNullOrEmpty(cookie))
            {
                HttpContext.Response.Cookies.Delete("parsmvcBasket");
            }

            await _signInManager.SignOutAsync();

            TempData["msg"] = "با موفقیت از سیستم خارج شدید. |success";

            if (returnUrl != null)
            {
                return LocalRedirect(returnUrl);
            }
            else
            {
                return RedirectToAction("Index", "Home");
            }
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string returnUrl)
        {
            if (User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Index", "Home");
            }
            ViewBag.returnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Login(LoginVM Input)
        {
            if (ModelState.IsValid)
            {
                // This doesn't count login failures towards account lockout
                // To enable password failures to trigger account lockout, set lockoutOnFailure: true

                Input.Password = Input.Password.PersianToEnglish();
                Input.Username = Input.Username.PersianToEnglish();
                var result = await _signInManager.PasswordSignInAsync(userName: Input.Username, password: Input.Password, isPersistent: Input.RememberMe, lockoutOnFailure: false);
                if (result.Succeeded)
                {
                    var user = await _userManager.FindByNameAsync(Input.Username);

                    // getting basket from cookie and move to user
                    HttpContext.Request.Cookies.TryGetValue("parsmvcBasket", out string cookie);
                    if (cookie != null)
                    {
                        var cookieBasket = await db.Order.SingleOrDefaultAsync(a => a.CookieValue.Equals(cookie) && a.Status.Equals((byte)OrderStatus.Initial));
                        if (cookieBasket != null)
                        {
                            if (cookieBasket.Status.Equals(0) && cookieBasket.LastUpdate < DateTime.Now.AddDays(-30))
                            {
                                db.Remove(cookieBasket);
                                await db.SaveChangesAsync();
                            }
                            else
                            {
                                var userBasket = await db.Order.SingleOrDefaultAsync(a => a.UserId.Equals(user.Id) && a.CookieValue != cookie && a.Status.Equals((byte)OrderStatus.Initial));
                                if (userBasket != null)
                                {
                                    if (userBasket.Status.Equals((byte)OrderStatus.Initial) && userBasket.LastUpdate < DateTime.Now.AddDays(-30))
                                    {
                                        db.Remove(userBasket);
                                        await db.SaveChangesAsync();
                                    }
                                    else
                                    {
                                        var productsInUserBasket = userBasket.OrderDetails.Select(a => a.ProductId).ToList();
                                        foreach (var item in cookieBasket.OrderDetails)
                                        {
                                            if (productsInUserBasket.Contains(item.ProductId))
                                            {
                                                var i = userBasket.OrderDetails.Where(a => a.ProductId.Equals(item.ProductId)).Single();
                                                db.Remove(i);
                                            }
                                            item.OrderId = userBasket.Id;
                                            db.Update(item);
                                        }
                                        userBasket.CookieValue = cookie;
                                        userBasket.LastUpdate = cookieBasket.LastUpdate;
                                        db.Update(userBasket);
                                        try
                                        {
                                            await db.SaveChangesAsync();
                                            db.Remove(cookieBasket);
                                            await db.SaveChangesAsync();
                                        }
                                        catch (Exception)
                                        {
                                            throw;
                                        }
                                    }
                                }
                                else
                                {
                                    if (cookieBasket.UserId != user.Id)
                                    {
                                        cookieBasket.UserId = user.Id;
                                        db.Update(cookieBasket);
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
                        }
                    }
                    // end

                    var returnUrl = Request.Form["returnUrl"].ToString();
                    if (!string.IsNullOrWhiteSpace(returnUrl))
                    {
                        return LocalRedirect(returnUrl);
                    }

                    if (await _userManager.IsInRoleAsync(user, "Admin"))
                    {
                        return RedirectToAction("Index", "Admin");
                    }
                    return RedirectToAction("Index", "Home");
                }
                if (result.RequiresTwoFactor)
                {
                    return RedirectToAction("LoginWith2fa", new { Input.RememberMe });
                }
                if (result.IsLockedOut)
                {
                    var user = await _userManager.FindByNameAsync(Input.Username);
                    if (!string.IsNullOrWhiteSpace(user.LockoutReason))
                    {
                        TempData["msg"] = user.LockoutReason + " |danger";
                    }
                    return RedirectToAction("Lockout");
                }
                else
                {
                    var user = await _userManager.FindByNameAsync(Input.Username);
                    if (!await _userManager.IsPhoneNumberConfirmedAsync(user))
                    {
                        TempData["msg"] = "شماره تلفن همراه شما تایید نشده است. |danger";
                        return RedirectToAction("SendNewCode", new { phoneNumber = Input.Username });
                    }
                    ModelState.AddModelError(string.Empty, "خطای ورود به سیستم! شماره تلفن همراه یا کلمه عبور را اشتباه وارد کرده باشید.");
                }
            }
            return View();
        }

        [AllowAnonymous]
        public IActionResult Lockout()
        {
            return View();
        }

        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Register()
        {
            if (User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Index", "Home");
            }
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateRecaptcha]
        public async Task<IActionResult> Register(RegisterVM Input)
        {
            if (ModelState.IsValid)
            {
                Input.Username = Input.Username.PersianToEnglish();
                var user = new ApplicationUser
                {
                    Gender = Input.Gender,
                    UserName = Input.Username,
                    Firstname = Input.Firstname,
                    Lastname = Input.Lastname,
                    PhoneNumber = Input.Username,
                    PhoneNumberConfirmed = false,
                    RegisterDate = DateTime.Now
                };

                Input.Password = Input.Password.PersianToEnglish();
                Input.ConfirmPassword = Input.ConfirmPassword.PersianToEnglish();
                var result = await _userManager.CreateAsync(user, Input.Password);
                if (result.Succeeded)
                {
                    var code = await _userManager.GenerateChangePhoneNumberTokenAsync(user, Input.Username);
                    var res = await _smsSender.SendPattern(user.PhoneNumber, code, "activate");;
                    if (res.Equals("ok"))
                    {
                        _memoryCache.Set("PhoneNumber", user.PhoneNumber, new MemoryCacheEntryOptions { Priority = CacheItemPriority.High, SlidingExpiration = TimeSpan.FromMinutes(20) });
                        return RedirectToAction("ConfirmPhoneNumber");
                    }
                    else
                    {
                        TempData["msg"] = "به علت شلوغی خطوط پیامک تایید برای شما ارسال نشد. لطفا دوباره تلاش کنید. |danger";
                        return RedirectToAction("SendNewCode", new { phoneNumber = user.PhoneNumber });
                    }
                }
                foreach (var error in result.Errors)
                {
                    if (error.Code.Equals("PasswordRequiresLower"))
                    {
                        error.Description = "کلمه عبور باید حاوی یک حرف انگلیسی کوچک باشد ('a'-'z')";
                    }
                    if (error.Code.Equals("PasswordRequiresDigit"))
                    {
                        error.Description = "کلمه عبور باید حاوی یک عدد باشد ('0'-'9')";
                    }
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            // If we got this far, something failed, redisplay form
            return View();
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> ConfirmEmail(string userId, string code)
        {
            if (userId == null || code == null)
            {
                return RedirectToAction("Index", "Home");
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return NotFound($"Unable to load user with ID '{userId}'.");
            }

            var result = await _userManager.ConfirmEmailAsync(user, code);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException($"Error confirming email for user with ID '{userId}':");
            }

            return View();
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult ConfirmPhoneNumber()
        {
            var mobile = _memoryCache.Get("PhoneNumber");
            if (mobile != null)
            {
                ViewData["PhoneNumber"] = (string)mobile;
                return View();
            }
            else
            {
                return RedirectToAction("SendNewCode");
            }
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> ConfirmPhoneNumber(ConfirmPhoneNumberVM Input)
        {
            if (ModelState.IsValid)
            {
                Input.Code = Input.Code.PersianToEnglish();
                Input.PhoneNumber = Input.PhoneNumber.PersianToEnglish();
                var user = await _userManager.FindByNameAsync(Input.PhoneNumber);
                var result = await _userManager.ChangePhoneNumberAsync(user, user.PhoneNumber, Input.Code);
                if (result.Succeeded)
                {
                    user.ConfirmationDate = DateTime.Now;
                    await _userManager.UpdateAsync(user);
                    if (result.Succeeded)
                    {
                        TempData["msg"] = "شماره موبایل شما تایید شد. لطفا وارد شوید. |success";
                        return RedirectToAction("Login");
                    }
                    else
                    {
                        TempData["msg"] = "عملیات با خطا مواجه شد. خطا در برقراری ارتباط با سرور. |danger";
                    }
                }
                else
                {
                    TempData["msg"] = "عملیات با خطا مواجه شد. کد وارد شده صحیح نیست. |danger";
                }
            }
            TempData["msg"] = "درخواست شما غیر مجاز است. |danger";

            var mobile = _memoryCache.Get("PhoneNumber");
            if (mobile != null)
            {
                ViewData["PhoneNumber"] = (string)mobile;
                return View();
            }
            else
            {
                return RedirectToAction("SendNewCode");
            }
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult SendNewCode(string phoneNumber)
        {
            if (!string.IsNullOrWhiteSpace(phoneNumber))
            {
                ViewData["phoneNumber"] = phoneNumber;
            }
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> SendNewCode(SendNewCodeVM Input)
        {
            if (ModelState.IsValid)
            {
                Input.PhoneNumber = Input.PhoneNumber.PersianToEnglish();
                var user = await _userManager.FindByNameAsync(Input.PhoneNumber);
                if (user != null)
                {
                    var code = await _userManager.GenerateChangePhoneNumberTokenAsync(user, user.PhoneNumber);

                    var res = await _smsSender.SendPattern(user.PhoneNumber, code, "activate");;
                    if (res.Equals("ok"))
                    {
                        _memoryCache.Set("PhoneNumber", user.PhoneNumber, new MemoryCacheEntryOptions { Priority = CacheItemPriority.High, SlidingExpiration = TimeSpan.FromMinutes(20) });
                        ViewData["PhoneNumber"] = Input.PhoneNumber;
                        return RedirectToAction("ConfirmPhoneNumber");
                    }
                }
            }
            TempData["msg"] = "درخواست شما غیر مجاز است. |danger";
            return View();
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> ForgotPassword(SendNewCodeVM Input)
        {
            if (ModelState.IsValid)
            {
                Input.PhoneNumber = Input.PhoneNumber.PersianToEnglish();
                var user = await _userManager.FindByNameAsync(Input.PhoneNumber);
                if (user == null || !(await _userManager.IsPhoneNumberConfirmedAsync(user)))
                {
                    // Don't reveal that the user does not exist or is not confirmed
                    return RedirectToAction("ResetPassword");
                }
                var code = await _userManager.GeneratePasswordResetTokenAsync(user);
                var res = await _smsSender.SendPattern(user.PhoneNumber, code, "reset");
                if (res.Equals("ok"))
                {
                    return RedirectToAction("ResetPassword");
                }

                // For more information on how to enable account confirmation and password reset please 
                // visit https://go.microsoft.com/fwlink/?LinkID=532713

                //var callbackUrl = Url.Page(
                //    "/Account/ResetPassword",
                //    pageHandler: null,
                //    values: new { code },
                //    protocol: Request.Scheme);

                //await _emailSender.SendEmailAsync(
                //    Input.PhoneNumber,
                //    "Reset Password",
                //    $"Please reset your password by <a href='{HtmlEncoder.Default.Encode(callbackUrl)}'>clicking here</a>.");
            }
            return View();
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult ResetPassword()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> ResetPassword(ResetPasswordVM Input)
        {
            if (!ModelState.IsValid)
            {
                return View();
            }

            Input.PhoneNumber = Input.PhoneNumber.PersianToEnglish();
            Input.Code = Input.Code.PersianToEnglish();
            Input.Password = Input.Password.PersianToEnglish();

            var user = await _userManager.FindByNameAsync(Input.PhoneNumber);
            if (user == null)
            {
                // Don't reveal that the user does not exist
                return RedirectToPage("ResetPasswordConfirmation");
            }

            var result = await _userManager.ResetPasswordAsync(user, Input.Code, Input.Password);
            if (result.Succeeded)
            {
                return RedirectToPage("ResetPasswordConfirmation");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View();
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult ResetPasswordConfirmation()
        {
            return View();
        }

        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ChangePassword(ChangePasswordVM m)
        {
            if (!ModelState.IsValid)
            {
                return View();
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound($"Unable to load user with ID '{_userManager.GetUserId(User)}'.");
            }

            m.OldPassword = m.OldPassword.PersianToEnglish();
            m.NewPassword = m.NewPassword.PersianToEnglish();
            var changePasswordResult = await _userManager.ChangePasswordAsync(user, m.OldPassword, m.NewPassword);
            if (!changePasswordResult.Succeeded)
            {
                foreach (var error in changePasswordResult.Errors)
                {
                    if (error.Code.Equals("PasswordRequiresLower"))
                    {
                        error.Description = "کلمه عبور باید حاوی یک حرف انگلیسی کوچک باشد ('a'-'z')";
                    }
                    if (error.Code.Equals("PasswordRequiresDigit"))
                    {
                        error.Description = "کلمه عبور باید حاوی یک عدد باشد ('0'-'9')";
                    }
                    ModelState.AddModelError(string.Empty, error.Description);
                }
                return View();
            }

            await _signInManager.RefreshSignInAsync(user);
            TempData["msg"] = "کلمه عبور شما با موفقیت تغییر یافت. |success";

            return View();
        }
        #endregion

        public async Task<IActionResult> Index()
        {
            string userId = _userManager.GetUserId(User);

            var wishlist = await db.Wishlist.Where(w => w.UserId.Equals(userId)).Select(userWishList => new WishlistVM()
            {
                Id = userWishList.Id,
                ProductId = userWishList.ProductId,
                Title = userWishList.Product.Title,
                Picture = userWishList.Product.Picture,
                Price = userWishList.Product.ProductVariants.OrderBy(p => p.Price).Select(s => s.Price).First()
            }).OrderByDescending(a => a.Id).Take(3).ToListAsync();

            var latestOrders = await db.Order.Where(o => o.UserId.Equals(userId) && o.Status > (byte)OrderStatus.Initial).Select(order => new LatestUserOrderVM()
            {
                Id = order.Id,
                Number = order.Number,
                Amount = order.OrderDetails.Sum(a => a.Price * a.Quantity),
                PaymentAmount = order.PaymentAmount.Value,
                PaymentDate = order.PaymentDate.Value,
                PostPrice = order.PostPrice.Value,
                Status = order.Status
            }).OrderByDescending(a => a.PaymentDate).Take(4).ToListAsync();

            var userInfo = await _userManager.Users.AsNoTracking().Where(u => u.Id.Equals(userId)).Select(user => new UserInformationVM()
            {
                FullName = user.Firstname + " " + user.Lastname,
                Email = user.Email,
                NationalId = user.NationalId,
                Birth = user.Birth,
                Gender = user.Gender,
                PhoneNumber = user.PhoneNumber
            }).SingleAsync();

            return View(new UserProfileViewModel { LatestOrder = latestOrders, UserInformation = userInfo, WishlistInfo = wishlist });
        }

        #region EditUserInfo
        [HttpGet]
        public async Task<IActionResult> EditUserInfo()
        {
            var user = await _userManager.GetUserAsync(User);
            var model = new EditProfileVM
            {
                Id = user.Id,
                Avatar = user.Avatar,
                Email = user.Email,
                EmailConfirmed = user.EmailConfirmed,
                Firstname = user.Firstname,
                Lastname = user.Lastname,
                Tel = user.Tel,
                Gender = user.Gender,
                NationalId = user.NationalId,
                Birth = user.Birth
            };
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> EditUserInfo([Bind("Id,Email,Firstname,Lastname,Tel,Gender,NationalId,PhoneNumber,dateString")] EditProfileVM m, string dateString)
        {
            if (ModelState.IsValid)
            {
                var user = await _userManager.FindByIdAsync(m.Id);
                if (user != null)
                {
                    string[] birth = dateString.PersianToEnglish().Split('/');
                    user.Birth = new PersianDateTime(Convert.ToInt32(birth[0]), Convert.ToInt32(birth[1]), Convert.ToInt32(birth[2])).ToDateTime();
                    user.Firstname = m.Firstname;
                    user.Lastname = m.Lastname;

                    if (!string.IsNullOrWhiteSpace(m.Email))
                    {
                        m.Email = m.Email.PersianToEnglish();
                        if (user.Email != m.Email)
                        {
                            user.Email = m.Email;
                            if (user.EmailConfirmed)
                            {
                                user.EmailConfirmed = false;
                            }
                        }
                    }

                    if (!string.IsNullOrWhiteSpace(m.Tel))
                    {
                        m.Tel = m.Tel.PersianToEnglish();
                        user.Tel = m.Tel;
                    }

                    user.Gender = m.Gender;

                    if (!string.IsNullOrWhiteSpace(m.NationalId))
                    {
                        m.NationalId = m.NationalId.PersianToEnglish();
                        if (user.NationalId != m.NationalId)
                        {
                            if (await _userManager.Users.AnyAsync(a => a.NationalId.Equals(m.NationalId)))
                            {
                                TempData["msg"] = "کد ملی وارد شده معتبر نمی باشد. |danger";
                                return RedirectToAction("EditUserInfo");
                            }
                            else
                            {
                                m.NationalId = m.NationalId.Replace(" ", "");
                                m.NationalId = m.NationalId.Replace("-", "");
                                m.NationalId = m.NationalId.Replace("_", "");
                                m.NationalId = m.NationalId.Replace(".", "");
                                user.NationalId = m.NationalId;
                            }
                        }
                    }

                    var res = await _userManager.UpdateAsync(user);
                    if (res.Succeeded)
                    {
                        TempData["msg"] = "اطلاعات با موفقیت ثبت و ویرایش شد. |success";
                    }
                    else
                    {
                        TempData["msg"] = "عملیات با خطا مواجه شد. |danger";
                    }
                }
            }
            else
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. جزئیات: خطای اعتبار سنجی فرم رخ داده است؛ لطفا موارد ارسالی را بررسی و دوباره ارسال نمائید. |danger";
            }
            return RedirectToAction("EditUserInfo");
        }

        [HttpPost]
        public async Task<IActionResult> UploadAvatar([Bind("avatar,Id")] IFormFile avatar, string Id)
        {
            var user = await _userManager.FindByIdAsync(Id);
            if (user == null)
            {
                TempData["msg"] = "درخواست شما غیر مجاز است. |danger";
                return RedirectToAction("EditUserInfo");
            }

            var validTypes = new string[] { "image/jpeg", "image/png" };
            if (!validTypes.Contains(avatar.ContentType))
            {
                TempData["msg"] = "فرمت فایل ارسالی مجاز نیست. |danger";
                return RedirectToAction("EditUserInfo");
            }

            string path = Path.Combine(_environment.WebRootPath, "img\\user");
            string ext = Path.GetExtension(avatar.FileName).ToLower();
            var fileName = Id + ext;

            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }

            if (!string.IsNullOrEmpty(user.Avatar))
            {
                var currentAvatarPath = Path.Combine(_environment.WebRootPath, "img\\user", user.Avatar);
                if (System.IO.File.Exists(currentAvatarPath))
                {
                    System.IO.File.Delete(currentAvatarPath);
                }
            }

            using (Image img = Image.FromStream(avatar.OpenReadStream()))
            {
                var x = img.Resize(100, 100, true);
                x.Save(Path.Combine(path, fileName));
            }
            user.Avatar = fileName;

            var res = await _userManager.UpdateAsync(user);
            if (res.Succeeded)
            {
                Response.HttpContext.Session.SetString("Avatar", fileName);
                TempData["msg"] = "اطلاعات با موفقیت ثبت و ویرایش شد. |success";
            }
            else
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. |danger";
            }
            return RedirectToAction("EditUserInfo");
        }

        [HttpPost]
        public async Task<IActionResult> SendVerificationEmailAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound($"Unable to load user with ID '{_userManager.GetUserId(User)}'.");
            }
            var userId = user.Id;
            var email = user.Email;
            var code = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            var callbackUrl = Url.Action("ConfirmEmail", "Profile", values: new { userId = userId, code = code }, protocol: Request.Scheme);
            await _emailSender.SendEmailAsync(email, "فعال سازی ایمیل در دکتر فرش", $"کاربر گرامی، لطفا ایمیل خود را با <a href='{HtmlEncoder.Default.Encode(callbackUrl)}'>کلیک کردن این لینک</a> فعال نمائید.");
            TempData["msg"] = $"لینک فعال سازی ایمیل با موفقیت به آدرس ایمیل شما {email} ارسال شد. برای فعال سازی روی لینک موجود در ایمیل ارسالی ما کلیک نمائید. |success";
            return Redirect(Request.Headers["Referer"].ToString());
        }
        #endregion

        #region Orders
        [HttpGet]
        public async Task<IActionResult> Order(int? pageNumber)
        {
            IQueryable<Order> data = db.Order.Where(a => a.UserId.Equals(_userManager.GetUserId(User)) && a.Status > (byte)OrderStatus.Initial);
            var pageNum = pageNumber ?? 1;
            var onePageOfData = await data.OrderByDescending(a => a.PaymentDate.Value).ToPagedListAsync(pageNum, 10);
            ViewBag.data = onePageOfData;
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> OrderDetail(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return BadRequest();
            }
            var order = await db.Order.Where(a => a.Id.Equals(id) && a.UserId.Equals(_userManager.GetUserId(User))).SingleOrDefaultAsync();
            if (order != null)
            {
                return View(order);
            }
            else
            {
                return BadRequest();
            }
        }

        #endregion

        #region user WhishList

        [HttpGet]
        public async Task<IActionResult> Wishlist(int? pageNumber)
        {
            var userId = _userManager.GetUserId(User);

            var data = (from a in db.Wishlist
                        join b in db.Product on a.ProductId equals b.Id
                        let c = db.ProductVariant.Where(cc => cc.ProductId.Equals(b.Id)).OrderByDescending(cc => cc.Discount).FirstOrDefault()
                        where c != null
                        where a.UserId == userId
                        select new WishlistVM
                        {
                            Id = a.Id,
                            Picture = b.Picture,
                            Price = c.Price,
                            ProductId = b.Id,
                            Title = b.Title
                        }).AsNoTracking().OrderByDescending(a => a.Id);

            var pageNum = pageNumber ?? 1;
            var onePageOfData = await data.ToPagedListAsync(pageNum, 10);
            ViewBag.data = onePageOfData;
            return View();
        }

        public async Task<IActionResult> DeleteWishItem(int? id)
        {
            if (!id.HasValue)
            {
                return NotFound();
            }

            var userWishList = await db.Wishlist.FindAsync(id.Value);
            if (userWishList != null)
            {
                db.Remove(userWishList);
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
                return BadRequest();
            }

            return Redirect(Request.Headers["Referer"].ToString());
        }

        #endregion

        #region Address
        [HttpGet]
        public async Task<IActionResult> Address()
        {
            var userId = _userManager.GetUserId(User);
            ViewData["userId"] = userId;
            return View(await db.Address.Where(a => a.UserId.Equals(userId)).OrderByDescending(a => a.Id).ToListAsync());
        }

        [HttpPost]
        public async Task<IActionResult> Address(Address a)
        {
            if (!ModelState.IsValid)
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. جزئیات: خطای اعتبار سنجی فرم رخ داده است؛ لطفا موارد ارسالی را بررسی و دوباره ارسال نمائید. |danger";
                return RedirectToAction("Address");
            }
            db.Add(a);
            try
            {
                await db.SaveChangesAsync();
                TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
            }
            catch (Exception e)
            {
                TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
            }
            return RedirectToAction("Address");
        }

        [HttpPost]
        public async Task<IActionResult> DeleteAddress(int id)
        {
            var userId = _userManager.GetUserId(User);
            var item = await db.Address.SingleOrDefaultAsync(a => a.UserId.Equals(userId) && a.Id.Equals(id));
            if (item != null)
            {
                db.Address.Remove(item);
                try
                {
                    await db.SaveChangesAsync();
                    TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                }
                catch (Exception e)
                {
                    TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                }
                return RedirectToAction("Address");
            }
            else
            {
                return BadRequest();
            }
        }

        [HttpPost]
        public async Task<IActionResult> AddressDetail(int id)
        {
            var userId = _userManager.GetUserId(User);
            var item = await db.Address.SingleOrDefaultAsync(a => a.UserId.Equals(userId) && a.Id.Equals(id));
            if (item != null)
            {
                ViewData["state"] = await db.State.OrderBy(a => a.Name).ToListAsync();
                ViewData["city"] = await db.City.Where(a => a.StateId.Equals(item.StateId)).OrderBy(a => a.Name).ToListAsync();
                return PartialView("_EditAddress", item);
            }
            else
            {
                return BadRequest();
            }
        }

        [HttpPost]
        public async Task<IActionResult> EditAddress(Address ad)
        {
            var userId = _userManager.GetUserId(User);
            var item = await db.Address.SingleOrDefaultAsync(a => a.UserId.Equals(userId) && a.Id.Equals(a.Id));
            if (item != null)
            {
                item.ReceiverName = ad.ReceiverName;
                item.PhoneNumber = ad.PhoneNumber;
                item.PostalAddress = ad.PostalAddress;
                item.PostalCode = ad.PostalCode;
                item.StateId = ad.StateId;
                item.CityId = ad.CityId;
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
                return RedirectToAction("Address");
            }
            else
            {
                return BadRequest();
            }
        }

        [HttpPost]
        public async Task<IActionResult> GetStates()
        {
            return Json(await db.State.Select(a => new { a.Id, a.Name }).OrderBy(a => a.Name).ToListAsync());
        }

        [HttpPost]
        public async Task<IActionResult> GetCities(int stateId)
        {
            return Json(await db.City.Where(a => a.StateId.Equals(stateId)).Select(a => new { a.Id, a.Name }).OrderBy(a => a.Name).ToListAsync());
        }
        #endregion

    }
}
