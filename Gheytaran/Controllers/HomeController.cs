using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Gheytaran.Models;
using Gheytaran.Data;
using Microsoft.EntityFrameworkCore;
using reCAPTCHA.AspNetCore.Attributes;
using Helpers;
using Microsoft.AspNetCore.Identity;
using MD.PersianDateTime.Standard;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using X.PagedList;
using Microsoft.AspNetCore.Authorization;
using Newtonsoft.Json;
using ZarinPal.Class;
using Dto.Payment;

namespace Gheytaran.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext db;
        private readonly SMSSender _smsSender;
        private readonly ILinkTools _linkTools;
        private readonly IMemoryCache _memoryCache;
        private readonly UserManager<ApplicationUser> _userManager;

        private readonly Payment _payment;
        private readonly Authority _authority;
        private readonly Transactions _transactions;
        private readonly Calculator _calculator = new Calculator();

        public HomeController(
            ApplicationDbContext context,
            SMSSender smsSender,
            ILinkTools linkTools,
            IMemoryCache memoryCache,
            UserManager<ApplicationUser> userManager)
        {
            db = context;
            _smsSender = smsSender;
            _linkTools = linkTools;
            _memoryCache = memoryCache;
            _userManager = userManager;

            var expose = new Expose();
            _payment = expose.CreatePayment();
            _authority = expose.CreateAuthority();
            _transactions = expose.CreateTransactions();
        }

        public async Task<IActionResult> Index()
        {
            var config = await db.Config.AsNoTracking().Select(a => new { a.HomeTitle, a.HomeMetaDesc, a.HomeActiveSliderCategoryId, a.Domain }).FirstAsync();

            var specials = await db.ProductVariant.AsNoTracking().OrderByDescending(a => a.Discount).Select(a => a.ProductId).Distinct().Take(10).ToListAsync();
            var specialDiscount = await (from a in db.Product
                                         let b = db.ProductVariant.Where(bb => bb.ProductId.Equals(a.Id)).OrderByDescending(a => a.Discount).FirstOrDefault()
                                         where b != null
                                         join c in db.Size on b.SizeId equals c.Id
                                         where specials.Contains(a.Id) && !string.IsNullOrEmpty(a.Picture) && a.ProductVariants.Any() && a.ProductAttrs.Any()
                                         select new HomeProductV2VM
                                         {
                                             Id = a.Id,
                                             Title = a.Title,
                                             Picture = a.Picture,
                                             LastUpdate = a.LastUpdate,
                                             Size = c.Title,
                                             Variants = b
                                         }).AsNoTracking().OrderByDescending(a => a.Variants.Discount).ToListAsync();

            var mostSales = await (from a in db.Product
                                   join b in db.ProductVariant on a.Id equals b.ProductId
                                   join c in db.Size on b.SizeId equals c.Id
                                   where !string.IsNullOrEmpty(a.Picture) && a.ProductVariants.Any() && a.ProductAttrs.Any()
                                   orderby b.SalesCount descending
                                   select new HomeProductVM
                                   {
                                       Id = a.Id,
                                       Title = a.Title,
                                       LastUpdate = a.LastUpdate,
                                       Picture = a.Picture,
                                       Discount = b.Discount,
                                       Price = b.Price,
                                       Stock = b.Stock,
                                       Size = c.Title,
                                       DiscountedPrice = b.DiscountedPrice
                                   }).AsNoTracking().Take(10).ToListAsync();

            var popularProducts = await (from a in db.Product
                                         let b = db.ProductVariant.Where(bb => bb.ProductId.Equals(a.Id)).OrderBy(a => a.Price).FirstOrDefault()
                                         where b != null
                                         join c in db.Size on b.SizeId equals c.Id
                                         where !string.IsNullOrEmpty(a.Picture) && a.ProductVariants.Any() && a.ProductAttrs.Any()
                                         orderby a.ViewCount descending
                                         select new HomeProductV2VM
                                         {
                                             Id = a.Id,
                                             Title = a.Title,
                                             Picture = a.Picture,
                                             LastUpdate = a.LastUpdate,
                                             Size = c.Title,
                                             Variants = b
                                         }).AsNoTracking().Take(10).ToListAsync();

            return View(new HomeVM
            {
                Title = config.HomeTitle,
                Domain = config.Domain,
                Description = config.HomeMetaDesc,
                MostSales = mostSales,
                PopularProducts = popularProducts,
                SpecialDiscount = specialDiscount,
                Brands = await db.Brand.AsNoTracking().Where(a => a.Status).OrderBy(a => a.Title).ToListAsync(),
                UsersFeedbacks = await db.UsersFeedbackSlider.AsNoTracking().OrderBy(a => a.Sort).ToListAsync(),
                Posts = await db.Blog.AsNoTracking().OrderByDescending(a => a.Date).Select(a => new PostsVM
                {
                    Date = a.Date,
                    Id = a.Id,
                    Image = a.Image,
                    Title = a.Title
                }).ToListAsync(),
                MainSlider = await db.MainSlider.AsNoTracking().Where(a => a.Date.AddDays(a.Expire.Value) > DateTime.Now).OrderBy(a => a.Sort).ToListAsync()
            });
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
                var product = await db.Product.SingleOrDefaultAsync(a => a.Id.Equals(id.Value) && !string.IsNullOrEmpty(a.Picture) && a.ProductAttrs.Any() && a.ProductVariants.Any());
                if (product != null)
                {
                    product.ViewCount++;
                    db.Update(product);
                    try
                    {
                        await db.SaveChangesAsync();
                    }
                    catch (Exception e)
                    {
                        throw e;
                    }

                    ViewData["Config"] = await db.Config.AsNoTracking().Select(a => new ProductPageConfigVM
                    {
                        Domain = a.Domain,
                        ShippingTimeRange = a.ShippingTimeRange
                    }).FirstAsync();

                    var category = product.Category;
                    List<Category> parents = new List<Category>
                    {
                        category
                    };
                    if (category.NodeLevel > 1)
                    {
                        int node = category.NodeLevel;
                        int parent = category.ParentId;
                        while (node > 1)
                        {
                            var c = await db.Category.FromSqlInterpolated($"select * from dbo.Category where Id={parent} and IsActive=1").AsNoTracking().SingleAsync();
                            parents.Add(c);
                            node = c.NodeLevel;
                            parent = c.ParentId;
                        }
                    }
                    ViewData["parents"] = parents.OrderBy(a => a.NodeLevel).ToList();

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
        public async Task<IActionResult> GetProductSpecs(int? id)
        {
            if (!id.HasValue)
                return BadRequest();

            var product = await db.Product.AsNoTracking().SingleOrDefaultAsync(a => a.Id.Equals(id.Value));

            if (product != null)
            {
                var data = from a in db.ProductAttr
                           join b in db.Attr on a.AttrId equals b.Id
                           join c in db.AttrValue on a.ValueId equals c.Id
                           where a.ProductId.Equals(id.Value)
                           orderby b.Sort ascending
                           select new ProductSpecsVM { Name = b.Title, Value = c.Value };

                return PartialView("_ProductAttrTab", await data.AsNoTracking().ToListAsync());
            }
            else
                return NotFound();
        }

        [HttpPost]
        public async Task<IActionResult> GetProductComment(int? id)
        {
            if (!id.HasValue)
                return BadRequest();

            var product = await db.Product.AsNoTracking().SingleOrDefaultAsync(a => a.Id.Equals(id.Value));

            if (product != null)
            {
                if (User.Identity.IsAuthenticated)
                    ViewData["any"] = await db.Comment.AsNoTracking().AnyAsync(a => a.ProductId.Equals(id.Value) && a.UserId.Equals(_userManager.GetUserId(User)));
                else
                    ViewData["any"] = false;

                ViewData["productDetail"] = product;

                var data = from a in db.Comment
                           join b in db.ApplicationUser on a.UserId equals b.Id
                           where a.ProductId.Equals(id.Value) && a.IsConfirmed
                           orderby a.Date descending
                           select new ProductCommentsVM
                           {
                               Date = a.Date,
                               Id = a.Id,
                               Rating = a.Rating,
                               Text = a.Text,
                               Title = a.Title,
                               UserFullname = $"{b.Firstname} {b.Lastname}"
                           };

                return PartialView("_ProductCommentTab", await data.AsNoTracking().ToListAsync());
            }
            else
                return NotFound();
        }

        [HttpGet]
        [Authorize]
        [Route("product/new-comment/{id?}")]
        public async Task<IActionResult> NewComment(int? id)
        {
            if (!id.HasValue)
                return BadRequest();

            var product = await db.Product.FindAsync(id.Value);
            if (product == null)
                return NotFound();

            if (await db.Comment.AsNoTracking().AnyAsync(a => a.UserId.Equals(_userManager.GetUserId(User)) && a.ProductId.Equals(id.Value)))
            {
                TempData["msg"] = "شما قبلا برای این محصول نقد و بررسی ثبت نموده اید. |danger";
                if (string.IsNullOrEmpty(Request.Headers["Referer"].ToString()))
                    return RedirectToAction("Index");
                else
                    return Redirect(Request.Headers["Referer"].ToString());
            }

            ViewData["rules"] = await db.Config.AsNoTracking().Select(a => a.CommentRules).FirstAsync();

            var category = product.Category;
            List<Category> parents = new List<Category>
                    {
                        category
                    };
            if (category.NodeLevel > 1)
            {
                int node = category.NodeLevel;
                int parent = category.ParentId;
                while (node > 1)
                {
                    var c = await db.Category.FromSqlInterpolated($"select * from dbo.Category where Id={parent} and IsActive=1").AsNoTracking().SingleAsync();
                    parents.Add(c);
                    node = c.NodeLevel;
                    parent = c.ParentId;
                }
            }
            ViewData["parents"] = parents.OrderBy(a => a.NodeLevel).ToList();

            ViewData["product"] = product;
            return View();
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateComment(CreateCommentVM m)
        {
            if (!ModelState.IsValid || m.Rating < 1 || m.Rating > 5 || !await db.Product.AsNoTracking().AnyAsync(a => a.Id.Equals(m.ProductId)))
            {
                TempData["msg"] = "درخواست شما غیر مجاز است. لطفا فرم ارسالی را بررسی و دوباره ارسال نمائید. |danger";
                return Redirect(Request.Headers["Referer"].ToString());
            }
            db.Add(new Comment
            {
                IsConfirmed = false,
                ProductId = m.ProductId,
                Rating = m.Rating,
                Text = m.Text,
                Title = m.Title,
                UserId = _userManager.GetUserId(User)
            });
            try
            {
                await db.SaveChangesAsync();
                TempData["msg"] = "نقد و بررسی شما با موفقیت ثبت شد. پس از بررسی توسط مدیر سایت به نمایش گذاشته می شود. |success";
            }
            catch (Exception)
            {
                TempData["msg"] = "اتصال به پایگاه داده با خطا مواجه شد. لطفا دوباره امتحان کنید. |danger";
            }
            return RedirectToAction("Product", new { id = m.ProductId, title = _linkTools.EncodePersianLink(await db.Product.AsNoTracking().Where(a => a.Id.Equals(m.ProductId)).Select(a => a.Title).SingleAsync()) });
        }

        [HttpPost]
        public async Task<IActionResult> GetProductShortLink(int id)
        {
            var domain = await db.Config.AsNoTracking().Select(a => a.Domain).FirstAsync();
            var p = await db.ShortLink.Where(a => a.ItemId.Equals(id) && a.Type.Equals((int)ShortLinkType.Product)).SingleOrDefaultAsync();
            if (p != null)
            {
                return Json($"{domain}/p/{p.ShortKey}");
            }
            return Json(false);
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

        [HttpPost]
        public async Task<IActionResult> AddToCart(int? id, int? variantId)
        {
            if (!id.HasValue || !variantId.HasValue)
            {
                TempData["msg"] = "درخواست شما مجاز نیست |danger";
                return Redirect(Request.Headers["Referer"].ToString());
            }

            var product = await db.Product.AsNoTracking().SingleOrDefaultAsync(a => a.Id.Equals(id.Value));
            if (product == null)
            {
                TempData["msg"] = "درخواست شما مجاز نیست |danger";
                return Redirect(Request.Headers["Referer"].ToString());
            }

            var productVariant = await db.ProductVariant.AsNoTracking().SingleOrDefaultAsync(a => a.Id.Equals(variantId.Value));
            if (productVariant == null)
            {
                TempData["msg"] = "درخواست شما مجاز نیست |danger";
                return Redirect(Request.Headers["Referer"].ToString());
            }

            if (productVariant.Stock == 0)
            {
                TempData["msg"] = "محصول مورد نظر شما موجود نیست |danger";
                return Redirect(Request.Headers["Referer"].ToString());
            }

            var sizeTitle = await db.Size.AsNoTracking().Where(a => a.Id.Equals(productVariant.SizeId)).Select(a => a.Title).SingleAsync();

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
                var basket = await db.Order.SingleOrDefaultAsync(a => a.UserId.Equals(userId) && a.Status.Equals((byte)OrderStatus.Initial));
                if (basket != null)
                {
                    var basketItem = basket.OrderDetails.Where(a => a.ProductId.Equals(id.Value) && a.VariantId.Equals(variantId.Value)).SingleOrDefault();
                    if (basketItem != null)
                    {
                        if (basketItem.Quantity + 1 > productVariant.Stock)
                        {
                            TempData["msg"] = "کافی نیست. این محصول در سبد خرید شما وجود دارد. لطفا دوباره درخواست نفرمائید. |danger";
                            return Redirect(Request.Headers["Referer"].ToString());
                        }
                        else
                        {
                            basketItem.Quantity += 1;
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
                            Quantity = 1,
                            Discount = productVariant.Discount,
                            OrderId = basket.Id,
                            Price = productVariant.Price,
                            ProductId = id.Value,
                            VariantId = variantId.Value,
                            Size = sizeTitle
                        };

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
                    var totalPrice = basket.OrderDetails.Sum(a => a.Price * a.Quantity);
                    var discount = totalPrice * (basket.OrderDetails.Sum(a => a.Price * a.Quantity * a.Discount) / totalPrice) / 100;

                    basket.PostPrice = await CalcPostPrice(totalPrice, discount);
                    basket.LastUpdate = DateTime.Now;
                    db.Update(basket);
                    await db.SaveChangesAsync();
                }
                else
                {
                    Order o = new Order
                    {
                        CreateDate = DateTime.Now,
                        Status = (byte)OrderStatus.Initial,
                        UserId = userId,
                        CookieValue = cookieValue,
                        LastUpdate = DateTime.Now
                    };
                    db.Add(o);

                    var od = new OrderDetail
                    {
                        Quantity = 1,
                        Discount = productVariant.Discount,
                        OrderId = o.Id,
                        Price = productVariant.Price,
                        ProductId = id.Value,
                        VariantId = variantId.Value,
                        Size = sizeTitle
                    };

                    db.Add(od);
                    try
                    {
                        await db.SaveChangesAsync();

                        //calc post price
                        var b = await db.Order.FindAsync(o.Id);
                        var totalPrice = b.OrderDetails.Sum(a => a.Price * a.Quantity);
                        var discount = totalPrice * (b.OrderDetails.Sum(a => a.Price * a.Quantity * a.Discount) / totalPrice) / 100;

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
                var basket = await db.Order.SingleOrDefaultAsync(a => a.CookieValue.Equals(cookieValue) && a.Status.Equals((byte)OrderStatus.Initial));
                if (basket != null)
                {
                    var basketItem = basket.OrderDetails.Where(a => a.ProductId.Equals(id.Value) && a.VariantId.Equals(variantId.Value)).SingleOrDefault();
                    if (basketItem != null)
                    {
                        if (basketItem.Quantity + 1 > productVariant.Stock)
                        {
                            TempData["msg"] = "کافی نیست. این محصول در سبد خرید شما وجود دارد. لطفا دوباره درخواست نفرمائید. |danger";
                            return Redirect(Request.Headers["Referer"].ToString());
                        }
                        else
                        {
                            basketItem.Quantity += 1;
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
                            Quantity = 1,
                            Discount = productVariant.Discount,
                            OrderId = basket.Id,
                            Price = productVariant.Price,
                            ProductId = id.Value,
                            VariantId = variantId.Value,
                            Size = sizeTitle
                        };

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
                    var totalPrice = basket.OrderDetails.Sum(a => a.Price * a.Quantity);
                    var discount = totalPrice * (basket.OrderDetails.Sum(a => a.Price * a.Quantity * a.Discount) / totalPrice) / 100;

                    basket.PostPrice = await CalcPostPrice(totalPrice, discount);
                    basket.LastUpdate = DateTime.Now;
                    db.Update(basket);
                    await db.SaveChangesAsync();
                }
                else
                {
                    Order o = new Order
                    {
                        Id = Guid.NewGuid().ToString(),
                        Status = (byte)OrderStatus.Initial,
                        CookieValue = cookieValue
                    };
                    db.Add(o);

                    var od = new OrderDetail
                    {
                        Quantity = 1,
                        OrderId = o.Id,
                        Price = productVariant.Price,
                        Discount = productVariant.Discount,
                        ProductId = id.Value,
                        VariantId = variantId.Value,
                        Size = sizeTitle
                    };

                    db.Add(od);

                    try
                    {
                        await db.SaveChangesAsync();

                        //calc post price
                        var b = await db.Order.FindAsync(o.Id);
                        var totalPrice = b.OrderDetails.Sum(a => a.Price * a.Quantity);
                        var discount = totalPrice * (b.OrderDetails.Sum(a => a.Price * a.Quantity * a.Discount) / totalPrice) / 100;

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

            return RedirectToAction("Cart");
        }

        [Route("cart")]
        public async Task<IActionResult> Cart()
        {
            Order order;
            if (User.Identity.IsAuthenticated)
            {
                string userId = _userManager.GetUserId(User);
                order = await db.Order.SingleOrDefaultAsync(a => a.UserId.Equals(userId) && a.Status.Equals((byte)OrderStatus.Initial));
            }
            else
            {
                HttpContext.Request.Cookies.TryGetValue("parsmvcBasket", out string cookie);
                if (!string.IsNullOrEmpty(cookie))
                {
                    order = await db.Order.SingleOrDefaultAsync(a => a.CookieValue.Equals(cookie) && a.Status.Equals((byte)OrderStatus.Initial));
                }
                else
                {
                    order = null;
                }
            }
            //Checking inventory and price of products
            if (order != null)
            {
                var thisDate = order.LastUpdate;
                order = await CheckCartChanges(order);
                if (thisDate != order.LastUpdate)
                {
                    TempData["msg"] = "با عرض پوزش در حال حاضر، موجودی تعدادی از کالا ها کمتر از تعداد درخواستی شما است یا تغییری در میزان قیمت به وجود آمده است. لطفا دوباره بررسی نمائید و در صورت تایید سفارش را تکمیل کنید. |danger";
                }
                order = await CheckCartPromoCode(order);
                if (thisDate != order.LastUpdate)
                {
                    TempData["msg"] = "کد تخفیف وارد شده در سبد سفارش شما منقضی و حذف شده است. لطفا بررسی نمائید و در صورت تایید سفارش را تکمیل کنید. |danger";
                    return RedirectToAction("Cart");
                }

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

            }
            return View(order);
        }

        [HttpPost]
        public async Task<IActionResult> ChangeCartItemQuantity(string id, string type)
        {
            var orderDetail = await db.OrderDetail.SingleOrDefaultAsync(a => a.Id.Equals(id));
            if (orderDetail == null)
                return BadRequest();

            var order = orderDetail.Order;
            var productVariant = await db.ProductVariant.AsNoTracking().Where(a => a.Id.Equals(orderDetail.VariantId)).SingleAsync();
            if (type.ToLower().Equals("plus"))
            {
                orderDetail.Quantity += 1;
                if (productVariant.Stock == 0)
                {
                    db.OrderDetail.Remove(orderDetail);
                }
                else if (productVariant.Stock < orderDetail.Quantity)
                {
                    return BadRequest();
                }
                else
                {
                    orderDetail.Price = productVariant.Price;
                    orderDetail.Discount = productVariant.Discount;
                    db.Update(orderDetail);
                }
            }
            else
            {
                orderDetail.Quantity -= 1;
                if (productVariant.Stock == 0)
                {
                    db.OrderDetail.Remove(orderDetail);
                }
                else if (orderDetail.Quantity == 0)
                {
                    return BadRequest();
                }
                else
                {
                    orderDetail.Price = productVariant.Price;
                    orderDetail.Discount = productVariant.Discount;
                    db.Update(orderDetail);
                }
            }
            //calc post price
            var totalPrice = order.OrderDetails.Sum(a => a.Price * a.Quantity);
            var discount = totalPrice * (order.OrderDetails.Sum(a => a.Price * a.Quantity * a.Discount) / totalPrice) / 100;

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
            return PartialView("_Cart", order);
        }

        [HttpPost]
        public async Task<IActionResult> RemoveCartItem(string id)
        {
            var orderDetail = await db.OrderDetail.SingleOrDefaultAsync(a => a.Id.Equals(id));
            if (orderDetail == null)
                return BadRequest();

            var order = orderDetail.Order;

            db.OrderDetail.Remove(orderDetail);
            bool orderHasDetail = await db.OrderDetail.AnyAsync(a => a.OrderId.Equals(order.Id) && !a.Id.Equals(id));
            if (!orderHasDetail)
            {
                db.Remove(order);
                _memoryCache.Remove("cartId");
                HttpContext.Request.Cookies.TryGetValue("parsmvcBasket", out string cookie);
                if (!string.IsNullOrEmpty(cookie))
                {
                    HttpContext.Response.Cookies.Delete("parsmvcBasket");
                }
            }
            else
            {
                //calc post price
                var totalPrice = order.OrderDetails.Sum(a => a.Price * a.Quantity);
                var discount = totalPrice * (order.OrderDetails.Sum(a => a.Price * a.Quantity * a.Discount) / totalPrice) / 100;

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
            return PartialView("_Cart", order);
        }

        [HttpPost]
        public async Task<IActionResult> GetCartDropdown()
        {
            Order order;
            if (User.Identity.IsAuthenticated)
            {
                string userId = _userManager.GetUserId(User);
                order = await db.Order.SingleOrDefaultAsync(a => a.UserId.Equals(userId) && a.Status.Equals((byte)OrderStatus.Initial));
            }
            else
            {
                HttpContext.Request.Cookies.TryGetValue("parsmvcBasket", out string cookie);
                if (!string.IsNullOrEmpty(cookie))
                {
                    order = await db.Order.SingleOrDefaultAsync(a => a.CookieValue.Equals(cookie) && a.Status.Equals((byte)OrderStatus.Initial));
                }
                else
                {
                    order = null;
                }
            }
            //Checking inventory and price of products
            if (order != null)
            {
                order = await CheckCartChanges(order);
                order = await CheckCartPromoCode(order);
            }
            return PartialView("_CartDropdown", order);
        }

        [HttpPost]
        public async Task<IActionResult> RemoveCartItemDrop(string id)
        {
            var orderDetail = await db.OrderDetail.SingleOrDefaultAsync(a => a.Id.Equals(id));
            if (orderDetail == null)
                return BadRequest();

            var order = orderDetail.Order;

            db.OrderDetail.Remove(orderDetail);
            bool orderHasDetail = await db.OrderDetail.AnyAsync(a => a.OrderId.Equals(order.Id) && !a.Id.Equals(id));
            if (!orderHasDetail)
            {
                db.Remove(order);
                _memoryCache.Remove("cartId");
                HttpContext.Request.Cookies.TryGetValue("parsmvcBasket", out string cookie);
                if (!string.IsNullOrEmpty(cookie))
                {
                    HttpContext.Response.Cookies.Delete("parsmvcBasket");
                }
            }
            else
            {
                //calc post price
                var totalPrice = order.OrderDetails.Sum(a => a.Price * a.Quantity);
                var discount = totalPrice * (order.OrderDetails.Sum(a => a.Price * a.Quantity * a.Discount) / totalPrice) / 100;

                order.PostPrice = await CalcPostPrice(totalPrice, discount);
                db.Update(order);
            }
            try
            {
                await db.SaveChangesAsync();
                if (!orderHasDetail)
                {
                    return PartialView("_CartDropdown");
                }
            }
            catch (Exception)
            {
                throw;
            }
            return PartialView("_CartDropdown", order);
        }

        [HttpGet]
        [Authorize]
        [Route("cart/checkout")]
        public async Task<IActionResult> Checkout()
        {
            string userId = _userManager.GetUserId(User);
            if (!await db.Address.AsNoTracking().AnyAsync(a => a.UserId.Equals(userId)))
            {
                TempData["msg"] = "برای ثبت سفارش، حداقل یک آدرس و گیرنده درج نمائید. |danger";
                return RedirectToAction("Address", "Profile");
            }

            var cache = _memoryCache.Get("cartId");
            if (cache != null)
            {
                string cartId = (string)cache;
                if (await db.OrderDetail.AnyAsync(a => a.OrderId.Equals(cartId)))
                {
                    var cart = await db.Order.SingleOrDefaultAsync(a => a.Id.Equals(cartId) && a.Status.Equals((byte)OrderStatus.Initial));

                    var thisDate = cart.LastUpdate;
                    cart = await CheckCartChanges(cart);
                    if (thisDate != cart.LastUpdate)
                    {
                        TempData["msg"] = "با عرض پوزش در حال حاضر، موجودی تعدادی از کالا ها کمتر از تعداد درخواستی شما است یا تغییری در میزان قیمت به وجود آمده است. لطفا دوباره بررسی نمائید و در صورت تایید سفارش را تکمیل کنید. |danger";
                        return RedirectToAction("Cart");
                    }
                    cart = await CheckCartPromoCode(cart);
                    if (thisDate != cart.LastUpdate)
                    {
                        TempData["msg"] = "کد تخفیف وارد شده در سبد سفارش شما منقضی و حذف شده است. لطفا بررسی نمائید و در صورت تایید سفارش را تکمیل کنید. |danger";
                        return RedirectToAction("Cart");
                    }

                    var totalPrice = cart.OrderDetails.Sum(a => a.Price * a.Quantity);
                    var discount = totalPrice * (cart.OrderDetails.Sum(a => a.Price * a.Quantity * a.Discount) / totalPrice) / 100;

                    if (!cart.AddressId.HasValue || string.IsNullOrEmpty(cart.AdditionalInfo))
                    {
                        var address = await db.Address.Where(a => a.UserId.Equals(userId)).OrderBy(a => a.Id).FirstAsync();
                        cart.AddressId = address.Id;
                        cart.AdditionalInfo = JsonConvert.SerializeObject(new OrderAdditionalInfoVM
                        {
                            Address = address.PostalAddress,
                            City = address.City.Name,
                            PhoneNumber = address.PhoneNumber,
                            PostalCode = address.PostalCode,
                            ReceiverName = address.ReceiverName,
                            State = address.State.Name
                        });
                    }

                    if (!cart.PaymentPortalId.HasValue)
                        cart.PaymentPortalId = await db.PaymentPortal.AsNoTracking().Where(a => a.Status).OrderBy(a => a.Id).Select(a => a.Id).FirstAsync();

                    cart.PostPrice = await CalcPostPrice(totalPrice, discount);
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


                    ViewData["Cart"] = cart;
                    ViewData["Address"] = await db.Address.Where(a => a.UserId.Equals(userId)).OrderBy(a => a.Id).ToListAsync();
                    ViewData["Portals"] = await db.PaymentPortal.AsNoTracking().Where(a => a.Status).OrderBy(a => a.Title).ToListAsync();
                    return View();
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
        public async Task<JsonResult> CheckPromoCode(string code)
        {
            string status = "danger";

            var codeInfo = await db.PromotionCode.SingleOrDefaultAsync(a => a.Code.Equals(code.ToLower()));

            if (codeInfo == null || string.IsNullOrWhiteSpace(code))
                return Json(new
                {
                    msg = "کد وارد شده صحیح نیست.",
                    status
                });

            if (codeInfo.ExpireDate < DateTime.Now)
                return Json(new
                {
                    msg = "کد وارد شده منقضی شده است.",
                    status
                });

            string userId = _userManager.GetUserId(User);
            var cart = await db.Order.SingleOrDefaultAsync(a => a.UserId.Equals(userId) && a.Status.Equals((byte)OrderStatus.Initial));

            if (cart == null)
                return Json(new
                {
                    msg = "سبد خرید پیدا نشد.",
                    status
                });

            if (cart.PromotionCodeId.HasValue)
                return Json(new { msg = "شما فقط از یک کد تخفیف می توانید برای یک سبد سفارش استفاده کنید.", status });

            if (!codeInfo.IsActiveForDiscounts)
            {
                var hasDiscountedProduct = await db.OrderDetail.AsNoTracking().AnyAsync(a => a.OrderId.Equals(cart.Id) && a.Discount > 0);
                if (hasDiscountedProduct)
                    return Json(new { msg = "این کد تخفیف قابل استفاده برای سبد هایی با محصولات بدون تخفیف می باشد.", status });
            }

            var totalPrice = cart.OrderDetails.Sum(a => a.Price * a.Quantity);
            var discount = totalPrice * (cart.OrderDetails.Sum(a => a.Price * a.Quantity * a.Discount) / totalPrice) / 100;
            var total = totalPrice + cart.PostPrice.Value - discount;

            if (codeInfo.CartMinimum.HasValue)
            {
                if (codeInfo.CartMinimum.Value > total)
                    return Json(new { msg = $"حداقل مبلغ سبد برای استفاده از این کد {codeInfo.CartMinimum.Value:N0} تومان است.", status });
            }

            if (codeInfo.CartMaximum.HasValue)
            {
                if (codeInfo.CartMaximum.Value < total)
                    return Json(new { msg = $"حداکثر مبلغ سبد برای استفاده از این کد {codeInfo.CartMaximum.Value:N0} تومان است.", status });
            }

            cart.PromotionCodeId = codeInfo.Id;
            db.Update(cart);
            try
            {
                await db.SaveChangesAsync();

                string codeUnit = "تومان";
                string paymentAmount = (total - codeInfo.Amount).ToString("N0");
                if (codeInfo.Type == (byte)PromoCodeType.Percent)
                {
                    codeUnit = "درصد";
                    var x = total * codeInfo.Amount / 100;
                    paymentAmount = (total - x).ToString("N0");
                }

                return Json(new { msg = "کد تخفیف با موفقیت در سبد اعمال شد.", status = "success", codeAmount = codeInfo.Amount.ToString("N0"), codeUnit, paymentAmount });
            }
            catch (Exception)
            {
                return Json(new
                {
                    msg = "خطای سرور. لطفا لحظاتی دیگر دوباره امتحان کنید.",
                    status
                });
            }
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> SetCartAddress(int? id, string oId)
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
            var cart = await db.Order.FindAsync(oId);

            cart.AddressId = address.Id;
            cart.AdditionalInfo = JsonConvert.SerializeObject(new OrderAdditionalInfoVM
            {
                Address = address.PostalAddress,
                City = address.City.Name,
                PhoneNumber = address.PhoneNumber,
                PostalCode = address.PostalCode,
                ReceiverName = address.ReceiverName,
                State = address.State.Name
            });
            cart.LastUpdate = DateTime.Now;
            db.Update(cart);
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

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> Payment([Bind("portal,address")] int portal, int address)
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
                    var thisDate = order.LastUpdate;
                    order = await CheckCartChanges(order);
                    if (thisDate != order.LastUpdate)
                    {
                        TempData["msg"] = "با عرض پوزش در حال حاضر، موجودی تعدادی از کالا ها کمتر از تعداد درخواستی شما است یا تغییری در میزان قیمت به وجود آمده است. لطفا دوباره بررسی نمائید و در صورت تایید سفارش را تکمیل کنید. |danger";
                        return RedirectToAction("Cart");
                    }
                    order = await CheckCartPromoCode(order);
                    if (thisDate != order.LastUpdate)
                    {
                        TempData["msg"] = "کد تخفیف وارد شده در سبد سفارش شما منقضی و حذف شده است. لطفا بررسی نمائید و در صورت تایید سفارش را تکمیل کنید. |danger";
                        return RedirectToAction("Cart");
                    }

                    var price = order.OrderDetails.Sum(a => a.Price * a.Quantity);

                    var discount = price * (order.OrderDetails.Sum(a => a.Price * a.Quantity * a.Discount) / price) / 100;

                    var postPrice = order.PostPrice.Value;

                    var totalPrice = price + postPrice - discount;

                    if (order.PromotionCodeId.HasValue)
                    {
                        var codeInfo = order.PromotionCode;
                        if (codeInfo.Type.Equals((byte)PromoCodeType.Amount))
                            totalPrice -= codeInfo.Amount;
                        else
                        {
                            var x = totalPrice * codeInfo.Amount / 100;
                            totalPrice -= x;
                        }
                    }

                    order.LastUpdate = DateTime.Now;
                    order.PaymentAmount = totalPrice;

                    var portals = await db.PaymentPortal.AsNoTracking().Where(a => a.Status).ToListAsync();

                    if (portal == portals.Where(a => a.Title.Contains("زرین")).Single().Id)
                    {
                        var callbackUrl = Url.Action("PaymentVerification", "Home", new { order.Id, portal });
                        var conf = await db.Config.AsNoTracking().Select(a => new { a.Domain, a.Tel, a.Email, a.ZarinpalMerchant, a.ZarinpalMode, a.ZarinpalUrl }).FirstAsync();

                        var mode = ZarinPal.Class.Payment.Mode.sandbox;
                        if (conf.ZarinpalMode)
                            mode = ZarinPal.Class.Payment.Mode.zarinpal;

                        var res = await _payment.Request(new DtoRequest()
                        {
                            Mobile = conf.Tel,
                            CallbackUrl = $"{conf.Domain}{callbackUrl}",
                            Description = "پرداخت فاکتور دکتر فرش",
                            Email = conf.Email,
                            Amount = Convert.ToInt32(totalPrice),
                            MerchantId = conf.ZarinpalMerchant
                        }, mode);

                        if (res.Status == 100)
                        {
                            order.AddressId = address;
                            order.PaymentPortalId = portal;
                            order.AuthCode = res.Authority.TrimStart('0');
                            try
                            {
                                await db.SaveChangesAsync();
                                return Redirect($"{conf.ZarinpalUrl}{res.Authority}");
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
                    var order = await db.Order.SingleOrDefaultAsync(a => a.Id.Equals(id) && a.AuthCode.Equals(authority.TrimStart('0')) && a.Status.Equals((byte)OrderStatus.Initial));
                    if (order != null)
                    {
                        var config = await db.Config.FirstAsync();

                        var mode = ZarinPal.Class.Payment.Mode.sandbox;
                        if (config.ZarinpalMode)
                            mode = ZarinPal.Class.Payment.Mode.zarinpal;

                        var res = await _payment.Verification(new DtoVerification
                        {
                            Amount = Convert.ToInt32(order.PaymentAmount.Value),
                            MerchantId = config.ZarinpalMerchant,
                            Authority = authority
                        }, mode);

                        if (res.Status == 100)
                        {
                            //generating order number
                            order.Number = config.OrderNumber.ToString();
                            config.OrderNumber = config.OrderNumber + 1;
                            db.Update(config);
                            //end 
                            order.RefId = res.RefId.ToString();
                            order.PaymentDate = DateTime.Now;
                            order.Status = (byte)OrderStatus.PaymentDone;
                            db.Update(order);

                            foreach (var item in order.OrderDetails)
                            {
                                var variant = await db.ProductVariant.SingleAsync(a => a.Id.Equals(item.VariantId));
                                variant.Stock -= item.Quantity;
                                variant.SalesCount += item.Quantity;
                                db.Update(variant);
                            }

                            try
                            {
                                await db.SaveChangesAsync();
                                var r = await _smsSender.SendPattern(order.ApplicationUser.PhoneNumber, $"{order.Number}|{order.ApplicationUser.Firstname} {order.ApplicationUser.Lastname}", "order0");
                                var r2 = await _smsSender.SendPattern(config.OrderNotificationPhoneNumber, order.Number, "order-admin");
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
                            if (order.Status.Equals((byte)OrderStatus.Initial))
                            {
                                order.RefId = res.Status.ToString();
                                order.Status = (byte)OrderStatus.Unverified;
                                order.PaymentDate = DateTime.Now;
                                db.Update(order);
                                try
                                {
                                    await db.SaveChangesAsync();
                                    HttpContext.Request.Cookies.TryGetValue("parsmvcBasket", out string cookie);
                                    if (!string.IsNullOrEmpty(cookie))
                                    {
                                        HttpContext.Response.Cookies.Delete("parsmvcBasket");
                                    }
                                }
                                catch (Exception)
                                {
                                    ViewData["result"] = $"خطای ارتباط با سرور رخ داده است. در صورت کسر وجه با فروشگاه تماس حاصل فرمائید. کد پیگیری: {authority.TrimStart('0')}|nok";
                                }
                                ViewBag.authority = authority.TrimStart('0');
                                ViewBag.statusCode = res.Status;
                            }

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

        [HttpPost]
        public async Task<IActionResult> AjaxSearch(string keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword))
            {
                return Json(false);
            }
            var data = db.Product.AsNoTracking().Where(a => !string.IsNullOrEmpty(a.Picture) && a.ProductAttrs.Any() && a.ProductVariants.Any() && (a.Title.Contains(keyword) || a.Subtitle.Contains(keyword))).Select(a => new SearchVM
            {
                Id = a.Id,
                Picture = a.Picture,
                Title = a.Title
            });
            return Json(new { list = await data.OrderBy(a => a.Title).Take(10).ToListAsync(), count = await data.CountAsync() });
        }

        [Route("search/{p?}")]
        public async Task<IActionResult> Search(string q, int? p, bool? stock, int[] brand, int[] size, string sort, double? min, double? max)
        {
            if (Request.IsAjaxRequest())
            {
                var data = from a in db.Product
                           join b in db.ProductVariant on a.Id equals b.ProductId
                           join c in db.Size on b.SizeId equals c.Id
                           where !string.IsNullOrEmpty(a.Picture) && a.ProductVariants.Any() && a.ProductAttrs.Any() && (a.Title.Contains(q) || a.Subtitle.Contains(q)) && min.Value <= b.DiscountedPrice && max.Value >= b.DiscountedPrice
                           select new { a, b, c.Title };

                if (stock.HasValue)
                {
                    if (stock.Value)
                    {
                        data = data.Where(a => a.b.Stock > 0);
                    }
                    ViewBag.stock = stock.Value;
                }

                if (brand.Length > 0)
                    data = data.Where(a => brand.Contains(a.a.BrandId));

                if (size.Length > 0)
                    data = data.Where(a => size.Contains(a.b.SizeId));

                data = sort switch
                {
                    "popular" => data.OrderByDescending(a => a.a.ViewCount),
                    "recent" => data.OrderByDescending(a => a.a.LastUpdate),
                    "off" => data.OrderByDescending(a => a.b.Discount),
                    "priceAsc" => data.OrderBy(a => a.b.DiscountedPrice),
                    "priceDesc" => data.OrderByDescending(a => a.b.DiscountedPrice),
                    _ => data.OrderBy(a => a.b.DiscountedPrice)
                };

                var pageNum = p ?? 1;
                var onePageOfData = await data.AsNoTracking().Select(a => new HomeProductVM
                {
                    Id = a.a.Id,
                    Title = a.a.Title,
                    Picture = a.a.Picture,
                    LastUpdate = a.a.LastUpdate,
                    Size = a.Title,
                    Discount = a.b.Discount,
                    Price = a.b.Price,
                    Stock = a.b.Stock,
                    DiscountedPrice = a.b.DiscountedPrice
                }).ToPagedListAsync(pageNum, 20);

                ViewBag.data = onePageOfData;
                ViewBag.q = q;
                ViewBag.stock = stock;
                ViewBag.brand = brand;
                ViewBag.size = size;
                ViewBag.sort = sort;
                ViewBag.min = min;
                ViewBag.max = max;
                return PartialView("_Search");
            }
            else
            {
                if (string.IsNullOrWhiteSpace(q))
                {
                    return BadRequest();
                }
                ViewData["categories"] = await db.Category.FromSqlRaw("select * from dbo.Category").AsNoTracking().Select(a => new NavbarPartialVM
                {
                    Id = a.Id,
                    Name = a.Name,
                    ParentId = a.ParentId,
                    Route = a.Route,
                    IsLastNode = a.IsLastNode,
                    Sort = a.Sort
                }).OrderBy(a => a.Sort).ToListAsync();
                ViewData["brands"] = await db.Brand.FromSqlRaw("select * from dbo.Brand where Status=1").AsNoTracking().OrderBy(a => a.Title).ToListAsync();
                ViewData["sizes"] = await db.Size.FromSqlRaw("select * from dbo.Size where Status=1").AsNoTracking().OrderBy(a => a.Title).ToListAsync();

                var data = from a in db.Product
                           join b in db.ProductVariant on a.Id equals b.ProductId
                           join c in db.Size on b.SizeId equals c.Id
                           where !string.IsNullOrEmpty(a.Picture) && a.ProductVariants.Any() && a.ProductAttrs.Any() && (a.Title.Contains(q) || a.Subtitle.Contains(q))
                           orderby b.DiscountedPrice ascending
                           select new HomeProductVM
                           {
                               Id = a.Id,
                               Title = a.Title,
                               Picture = a.Picture,
                               LastUpdate = a.LastUpdate,
                               Size = c.Title,
                               Discount = b.Discount,
                               Price = b.Price,
                               Stock = b.Stock,
                               DiscountedPrice = b.DiscountedPrice
                           };
                var pageNum = p ?? 1;
                var onePageOfData = await data.ToPagedListAsync(pageNum, 20);

                double maxPrice = 0;
                if (onePageOfData.Any())
                {
                    maxPrice = await (from a in db.Product
                                      join b in db.ProductVariant on a.Id equals b.ProductId
                                      where !string.IsNullOrEmpty(a.Picture) && a.ProductVariants.Any() && a.ProductAttrs.Any() && (a.Title.Contains(q) || a.Subtitle.Contains(q))
                                      select b).AsNoTracking().MaxAsync(a => a.DiscountedPrice);
                }
                ViewData["maxPrice"] = maxPrice;

                ViewBag.data = onePageOfData;
                ViewBag.q = q;
                return View();
            }
        }

        [Route("category/{route}")]
        public async Task<IActionResult> Category(string route)
        {
            if (string.IsNullOrWhiteSpace(route))
                return NotFound();

            var cat = await db.Category.FromSqlInterpolated($"select * from dbo.Category where Route={route} and IsActive=1").AsNoTracking().SingleOrDefaultAsync();
            if (cat == null)
                return NotFound();

            ViewData["cat"] = cat;
            if (cat.NodeLevel > 1)
            {
                int node = cat.NodeLevel;
                int parent = cat.ParentId;
                List<Category> parents = new List<Category>();
                while (node > 1)
                {
                    var c = await db.Category.FromSqlInterpolated($"select * from dbo.Category where Id={parent} and IsActive=1").AsNoTracking().SingleAsync();
                    parents.Add(c);
                    node = c.NodeLevel;
                    parent = c.ParentId;
                }
                ViewData["parents"] = parents.OrderBy(a => a.NodeLevel).ToList();
            }

            return View(await db.Category.FromSqlInterpolated($"select * from dbo.Category where ParentId={cat.Id} and IsActive=1").AsNoTracking().ToListAsync());
        }

        [Route("catalog/{route}/{p?}")]
        public async Task<IActionResult> Catalog(string route, int? p, bool? stock, string[] val, int[] brand, int[] size, string sort, string keyword, double? min, double? max)
        {
            if (string.IsNullOrWhiteSpace(route))
                return NotFound();

            var category = await db.Category.AsNoTracking().SingleOrDefaultAsync(a => a.Route.Equals(route) && a.IsActive);
            if (category == null)
                return NotFound();

            if (Request.IsAjaxRequest())
            {
                var data = from a in db.Product
                           join b in db.ProductVariant on a.Id equals b.ProductId
                           join c in db.Size on b.SizeId equals c.Id
                           where !string.IsNullOrEmpty(a.Picture) && a.ProductVariants.Any() && a.ProductAttrs.Any() && a.CategoryId.Equals(category.Id) && min.Value <= b.DiscountedPrice && max.Value >= b.DiscountedPrice
                           select new { a, b, c.Title };

                if (val.Length > 0)
                {
                    List<int> productIds = new List<int>();
                    foreach (var item in val)
                    {
                        var i = item.Split('-');
                        int attrId = Convert.ToInt32(i[0]);
                        int valueId = Convert.ToInt32(i[1]);
                        List<int> x = await db.ProductAttr.AsNoTracking().Where(a => a.AttrId.Equals(attrId) && a.ValueId.Equals(valueId) && !productIds.Contains(a.ProductId)).Select(a => a.ProductId).ToListAsync();
                        if (x.Count > 0)
                            productIds.AddRange(x);
                    }
                    var totalPrdIds = productIds.AsEnumerable().Distinct();
                    data = data.Where(a => totalPrdIds.Contains(a.a.Id));
                }

                if (!string.IsNullOrWhiteSpace(keyword))
                    data = data.Where(a => a.a.Title.Contains(keyword));

                if (stock.HasValue)
                {
                    if (stock.Value)
                    {
                        data = data.Where(a => a.b.Stock > 0);
                    }
                    ViewBag.stock = stock.Value;
                }

                if (brand.Length > 0)
                    data = data.Where(a => brand.Contains(a.a.BrandId));

                if (size.Length > 0)
                    data = data.Where(a => size.Contains(a.b.SizeId));

                data = sort switch
                {
                    "popular" => data.OrderByDescending(a => a.a.ViewCount),
                    "recent" => data.OrderByDescending(a => a.a.LastUpdate),
                    "off" => data.OrderByDescending(a => a.b.Discount),
                    "priceAsc" => data.OrderBy(a => a.b.DiscountedPrice),
                    "priceDesc" => data.OrderByDescending(a => a.b.DiscountedPrice),
                    _ => data.OrderBy(a => a.b.DiscountedPrice)
                };

                var pageNum = p ?? 1;
                var onePageOfData = await data.AsNoTracking().Select(a => new HomeProductVM
                {
                    Id = a.a.Id,
                    Title = a.a.Title,
                    Picture = a.a.Picture,
                    LastUpdate = a.a.LastUpdate,
                    Size = a.Title,
                    Discount = a.b.Discount,
                    Price = a.b.Price,
                    Stock = a.b.Stock,
                    DiscountedPrice = a.b.DiscountedPrice
                }).ToPagedListAsync(pageNum, 20);

                ViewBag.data = onePageOfData;
                ViewBag.keyword = keyword;
                ViewBag.stock = stock;
                ViewBag.brand = brand;
                ViewBag.size = size;
                ViewBag.sort = sort;
                ViewBag.val = val;
                ViewBag.min = min;
                ViewBag.max = max;

                return PartialView("_Catalog");
            }
            else
            {
                ViewData["cat"] = category;
                if (category.NodeLevel > 1)
                {
                    int node = category.NodeLevel;
                    int parent = category.ParentId;
                    List<Category> parents = new List<Category>();
                    while (node > 1)
                    {
                        var c = await db.Category.FromSqlInterpolated($"select * from dbo.Category where Id={parent} and IsActive=1").AsNoTracking().SingleAsync();
                        parents.Add(c);
                        node = c.NodeLevel;
                        parent = c.ParentId;
                    }
                    ViewData["parents"] = parents.OrderBy(a => a.NodeLevel).ToList();
                    ViewData["attr"] = await db.Attr.FromSqlInterpolated($"select * from dbo.Attr where Filter=1 and CategoryId={parents.Where(b => b.ParentId.Equals(0)).Single().Id}").ToListAsync();
                }
                else
                {
                    ViewData["attr"] = await db.Attr.FromSqlInterpolated($"select * from dbo.Attr where Filter=1 and CategoryId={category.Id}").ToListAsync();
                }

                var pageNum = p ?? 1;
                var onePageOfData = await (from a in db.Product
                                           join b in db.ProductVariant on a.Id equals b.ProductId
                                           join c in db.Size on b.SizeId equals c.Id
                                           where !string.IsNullOrEmpty(a.Picture) && a.ProductVariants.Any() && a.ProductAttrs.Any() && a.CategoryId.Equals(category.Id)
                                           orderby b.DiscountedPrice ascending
                                           select new HomeProductVM
                                           {
                                               Id = a.Id,
                                               Title = a.Title,
                                               Picture = a.Picture,
                                               LastUpdate = a.LastUpdate,
                                               Size = c.Title,
                                               Discount = b.Discount,
                                               Price = b.Price,
                                               Stock = b.Stock,
                                               DiscountedPrice = b.DiscountedPrice
                                           }).ToPagedListAsync(pageNum, 20);
                ViewBag.data = onePageOfData;

                ViewData["brands"] = await db.Brand.FromSqlRaw("select * from dbo.Brand where Status=1").AsNoTracking().OrderBy(a => a.Title).ToListAsync();
                ViewData["sizes"] = await db.Size.FromSqlRaw("select * from dbo.Size where Status=1").AsNoTracking().OrderBy(a => a.Title).ToListAsync();

                double maxPrice = 0;
                if (onePageOfData.Any())
                {
                    maxPrice = await (from a in db.Product
                                      join b in db.ProductVariant on a.Id equals b.ProductId
                                      where !string.IsNullOrEmpty(a.Picture) && a.ProductVariants.Any() && a.ProductAttrs.Any() && a.CategoryId.Equals(category.Id)
                                      select b).AsNoTracking().MaxAsync(a => a.DiscountedPrice);
                }
                ViewData["maxPrice"] = maxPrice;

                return View();
            }
        }

        [Route("products/{key}")]
        public async Task<IActionResult> TagPage(string key, int? p, bool? stock, int[] brand, int[] size, string sort, double? min, double? max)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return BadRequest();
            }

            var data = from a in db.Product
                       join b in db.ProductVariant on a.Id equals b.ProductId
                       join c in db.Size on b.SizeId equals c.Id
                       where !string.IsNullOrEmpty(a.Picture) && a.ProductVariants.Any() && a.ProductAttrs.Any() && min.Value <= b.DiscountedPrice && max.Value >= b.DiscountedPrice
                       select new { a, b, c.Title };

            if (key.Equals("latest-product"))
            {
                data = data.OrderByDescending(a => a.a.LastUpdate);
                ViewBag.name = "محصولات جدید";
            }
            else if (key.Equals("popular"))
            {
                data = data.OrderByDescending(a => a.a.ViewCount);
                ViewBag.name = "محصولات محبوب";
            }
            else if (key.Equals("most-sales"))
            {
                data = data.OrderByDescending(a => a.b.SalesCount);
                ViewBag.name = "محصولات پرفروش";
            }
            else if (key.Equals("special-off"))
            {
                data = data.OrderByDescending(a => a.b.Discount);
                ViewBag.name = "تخفیف ویژه";
            }
            else
            {
                var tag = await db.Tag.AsNoTracking().SingleOrDefaultAsync(a => a.Type.Equals((byte)TagType.Product) && a.UniqueName.Equals(key));
                if (tag != null)
                {
                    var productIds = await db.ProductTag.FromSqlInterpolated($"select * from dbo.ProductTag where TagId={tag.Id}").AsNoTracking().Select(a => a.ProductId).ToListAsync();
                    data = data.Where(a => productIds.Contains(a.a.Id)).OrderBy(a => a.b.DiscountedPrice);
                    ViewBag.name = tag.Name;
                }
                else
                {
                    return NotFound();
                }
            }

            if (Request.IsAjaxRequest())
            {
                if (stock.HasValue)
                {
                    if (stock.Value)
                    {
                        data = data.Where(a => a.b.Stock > 0);
                    }
                    ViewBag.stock = stock.Value;
                }

                if (brand.Length > 0)
                    data = data.Where(a => brand.Contains(a.a.BrandId));

                if (size.Length > 0)
                    data = data.Where(a => size.Contains(a.b.SizeId));

                if (!string.IsNullOrEmpty(sort))
                {
                    data = sort switch
                    {
                        "popular" => data.OrderByDescending(a => a.a.ViewCount),
                        "recent" => data.OrderByDescending(a => a.a.LastUpdate),
                        "off" => data.OrderByDescending(a => a.b.Discount),
                        "priceAsc" => data.OrderBy(a => a.b.DiscountedPrice),
                        "priceDesc" => data.OrderByDescending(a => a.b.DiscountedPrice),
                        _ => data.OrderBy(a => a.b.DiscountedPrice)
                    };
                }

                var pageNum = p ?? 1;
                var onePageOfData = await data.Select(a => new HomeProductVM
                {
                    Id = a.a.Id,
                    Title = a.a.Title,
                    Picture = a.a.Picture,
                    LastUpdate = a.a.LastUpdate,
                    Size = a.Title,
                    Discount = a.b.Discount,
                    Price = a.b.Price,
                    Stock = a.b.Stock,
                    DiscountedPrice = a.b.DiscountedPrice
                }).ToPagedListAsync(pageNum, 20);
                ViewBag.data = onePageOfData;
                ViewBag.key = key;
                ViewBag.min = min;
                ViewBag.max = max;

                return PartialView("_TagPage");
            }
            else
            {
                var pageNum = p ?? 1;
                var onePageOfData = await data.Select(a => new HomeProductVM
                {
                    Id = a.a.Id,
                    Title = a.a.Title,
                    Picture = a.a.Picture,
                    LastUpdate = a.a.LastUpdate,
                    Size = a.Title,
                    Discount = a.b.Discount,
                    Price = a.b.Price,
                    Stock = a.b.Stock,
                    DiscountedPrice = a.b.DiscountedPrice
                }).ToPagedListAsync(pageNum, 20);

                ViewBag.data = onePageOfData;
                ViewBag.key = key;

                ViewData["brands"] = await db.Brand.FromSqlRaw("select * from dbo.Brand where Status=1").AsNoTracking().OrderBy(a => a.Title).ToListAsync();
                ViewData["sizes"] = await db.Size.FromSqlRaw("select * from dbo.Size where Status=1").AsNoTracking().OrderBy(a => a.Title).ToListAsync();

                double maxPrice = 0;
                if (onePageOfData.Any())
                {
                    maxPrice = await (from a in db.Product
                                      join b in db.ProductVariant on a.Id equals b.ProductId
                                      where !string.IsNullOrEmpty(a.Picture) && a.ProductVariants.Any() && a.ProductAttrs.Any()
                                      select b).AsNoTracking().MaxAsync(a => a.DiscountedPrice);
                }
                ViewData["maxPrice"] = maxPrice;

                return View();
            }
        }

        [HttpGet("contact")]
        public async Task<IActionResult> Contact()
        {
            ViewData["Content"] = await db.Config.AsNoTracking().Select(a => new ContactUsVM
            {
                Address = a.Address,
                Content = a.ContactContent,
                Description = a.ContactMetaDesc,
                Title = a.ContactTitle,
                Email = a.Email,
                Instagram = a.Instagram,
                Tel = a.Tel,
                MapUrl = a.MapUrl
            }).FirstAsync();

            return View();
        }

        [HttpPost("contact")]
        [ValidateRecaptcha]
        [ValidateAntiForgeryToken()]
        public async Task<IActionResult> Contact(ContactUs c)
        {
            if (ModelState.IsValid)
            {
                db.Add(c);
                try
                {
                    await db.SaveChangesAsync();
                    TempData["msg"] = "پیغام شما برای کارشناسان ما ارسال شد. پس از بررسی در صورت لزوم با شما تماس گرفته می شود. |success";
                    return RedirectToAction("Index");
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

        [HttpGet("complaint")]
        public IActionResult Complaint()
        {
            return View();
        }

        [HttpPost("complaint")]
        [ValidateRecaptcha]
        [ValidateAntiForgeryToken()]
        public async Task<IActionResult> Complaint(Complaint c)
        {
            if (ModelState.IsValid)
            {
                c.IsRead = false;
                db.Add(c);
                try
                {
                    await db.SaveChangesAsync();
                    TempData["msg"] = "پیغام شما برای کارشناسان ما ارسال شد. پس از بررسی در صورت لزوم با شما تماس گرفته می شود. |success";
                    return RedirectToAction("Index");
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
            return View();
        }

        [HttpGet("blog")]
        public async Task<IActionResult> Blog(int? page)
        {
            ViewData["config"] = await db.Config.AsNoTracking().Select(a => new BlogConfigVM { Domain = a.Domain, Title = a.BlogTitle, Description = a.BlogMetaDesc }).FirstAsync();

            var pageNum = page ?? 1;
            var onePageOfData = await db.Blog.OrderByDescending(a => a.Date).ToPagedListAsync(pageNum, 10);
            ViewBag.data = onePageOfData;

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> BlogSearch(int? page, string key, byte order)
        {
            if (string.IsNullOrWhiteSpace(key))
                return BadRequest("کلید جستجو نباید خالی باشد.");

            var data = db.Blog.Where(a => a.Title.Contains(key));

            if (order.Equals(0))
                data = data.OrderBy(a => a.Date);
            else
                data = data.OrderByDescending(a => a.Date);

            var pageNum = page ?? 1;
            var onePageOfData = await data.ToPagedListAsync(pageNum, 10);
            ViewBag.data = onePageOfData;
            ViewBag.key = key;
            ViewBag.order = order;

            return PartialView("_Blog");
        }

        [Route("blog/{id}/{title?}")]
        public async Task<IActionResult> BlogDetail(int? id, string title)
        {
            if (!id.HasValue)
                return NotFound();

            var item = await db.Blog.FindAsync(id.Value);

            if (item == null)
                return NotFound();

            if (string.IsNullOrWhiteSpace(title))
            {
                return RedirectToActionPermanent("BlogDetail", new { id = item.Id, title = _linkTools.EncodePersianLink(item.Title.ToLower()) });
            }
            else
            {
                var decodedTitle = _linkTools.DecodePersianLink(title).Trim();
                if (decodedTitle != item.Title.ToLower().Trim())
                {
                    return RedirectToActionPermanent("BlogDetail", new { id = item.Id, title = _linkTools.EncodePersianLink(item.Title.ToLower()) });
                }
            }

            item.ViewCount += 1;
            db.Update(item);
            await db.SaveChangesAsync();

            var key = await db.ShortLink.AsNoTracking().SingleAsync(a => a.ItemId.Equals(item.Id) && a.Type.Equals((int)ShortLinkType.Blog));
            string domain = await db.Config.AsNoTracking().Select(a => a.Domain).FirstAsync();
            ViewData["ShortLink"] = System.Net.WebUtility.UrlEncode($"{domain}/b/{key.ShortKey}");
            ViewData["Domain"] = domain;

            return View(item);
        }

        [Route("blog/tag/{id}/{title}/{p?}")]
        public async Task<IActionResult> BlogTags(string id, string title, int? p)
        {
            if (string.IsNullOrWhiteSpace(id))
                return NotFound();

            var tag = await db.Tag.SingleOrDefaultAsync(a => a.UniqueName.Equals(id));

            if (tag == null)
                return NotFound();

            if (string.IsNullOrWhiteSpace(title))
            {
                return RedirectToActionPermanent("BlogTags", new { id = tag.Id, title = _linkTools.EncodePersianLink(tag.Name.ToLower()) });
            }
            else
            {
                var decodedTitle = _linkTools.DecodePersianLink(title).Trim();
                if (decodedTitle != tag.Name.ToLower().Trim())
                {
                    return RedirectToActionPermanent("BlogTags", new { id = tag.Id, title = _linkTools.EncodePersianLink(tag.Name.ToLower()) });
                }
            }

            var blogIds = await db.BlogTag.AsNoTracking().Where(a => a.TagId.Equals(tag.Id)).Select(a => a.BlogId).ToListAsync();

            var pageNum = p ?? 1;
            var onePageOfData = await db.Blog.Where(a => blogIds.Contains(a.Id)).OrderByDescending(a => a.Date).ToPagedListAsync(pageNum, 10);
            ViewBag.data = onePageOfData;
            ViewBag.tag = tag;
            ViewBag.domain = await db.Config.AsNoTracking().Select(a => a.Domain).FirstAsync();
            return View();
        }

        [Route("about")]
        public async Task<IActionResult> About()
        {
            ViewData["config"] = await db.Config.AsNoTracking().Select(a => new AboutConfigVM
            {
                Domain = a.Domain,
                Content = a.AboutUsContent,
                Description = a.AboutUsMetaDesc,
                Title = a.AboutUsTitle
            }).FirstAsync();
            return View();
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

        [Route("job")]
        public IActionResult Job()
        {
            return Json("This website developed by Hossein Babaei in fika render.");
        }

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

        private async Task<Order> CheckCartChanges(Order order)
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
            if (order.LastUpdate.AddDays(30) < DateTime.Now)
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
                bool save = false;
                List<OrderDetail> itemsToRemove = new List<OrderDetail>();
                List<OrderDetail> itemsToUpdate = new List<OrderDetail>();

                foreach (var item in order.OrderDetails)
                {
                    var product = await db.ProductVariant.AsNoTracking().Where(a => a.Id.Equals(item.VariantId)).Select(a => new { a.Price, a.Discount, a.Stock }).SingleAsync();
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
                    if (product.Stock == 0)
                    {
                        itemsToRemove.Add(item);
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
                    var totalPrice = order.OrderDetails.Sum(a => a.Price * a.Quantity);
                    var discount = totalPrice * (order.OrderDetails.Sum(a => a.Price * a.Quantity * a.Discount) / totalPrice) / 100;

                    order.PostPrice = await CalcPostPrice(totalPrice, discount);
                    order.LastUpdate = DateTime.Now;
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
            return order;
        }

        private async Task<Order> CheckCartPromoCode(Order order)
        {
            if (order.PromotionCodeId.HasValue)
            {
                var codeInfo = await db.PromotionCode.AsNoTracking().SingleAsync(a => a.Id.Equals(order.PromotionCodeId.Value));
                if (codeInfo.ExpireDate < DateTime.Now)
                {
                    order.PromotionCodeId = null;
                    order.LastUpdate = DateTime.Now;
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
            return order;
        }
    }
}
