using Gheytaran.Data;
using Gheytaran.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Gheytaran.Components
{
    public class MainLayout : ViewComponent
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public MainLayout(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IViewComponentResult> InvokeAsync(string where)
        {
            if (where.Equals("social-bar"))
            {
                return View("SocialBar", await _context.Config.AsNoTracking().Select(a => new SocialBarVM
                {
                    Instagram = a.Instagram,
                    Tel = a.Tel,
                    Telegram = a.Telegram,
                    Twitter = a.Twitter,
                    Whatsapp = a.Whatsapp
                }).FirstAsync());
            }
            else if (where.Equals("social-bar-bottom"))
            {
                return View("SocialBarBottom", await _context.Config.AsNoTracking().Select(a => new SocialBarVM
                {
                    Instagram = a.Instagram,
                    Tel = a.Tel,
                    Telegram = a.Telegram,
                    Twitter = a.Twitter,
                    Whatsapp = a.Whatsapp
                }).FirstAsync());
            }
            else if (where.Equals("navbar-lg"))
            {
                return View("NavbarLg", await _context.Category.AsNoTracking().Where(a => a.IsActive).Select(a => new NavbarPartialVM
                {
                    Id = a.Id,
                    Name = a.Name,
                    ParentId = a.ParentId,
                    Route = a.Route,
                    IsLastNode = a.IsLastNode,
                    Sort = a.Sort
                }).OrderBy(a => a.Sort).ToListAsync());
            }
            else if (where.Equals("footer"))
            {
                return View("Footer", await _context.Config.AsNoTracking().Select(a => new FooterVM
                {
                    Address = a.Address,
                    Email = a.Email,
                    Tel = a.Tel,
                    Text = a.FooterText
                }).FirstAsync());
            }
            else if (where.Equals("navbar-sm"))
            {
                return View("NavbarSm", await _context.Category.AsNoTracking().Where(a => a.IsActive).Select(a => new NavbarPartialVM
                {
                    Id = a.Id,
                    Name = a.Name,
                    ParentId = a.ParentId,
                    Route = a.Route,
                    IsLastNode = a.IsLastNode,
                    Sort = a.Sort
                }).OrderBy(a => a.Sort).ToListAsync());
            }
            else if (where.Equals("Basket"))
            {
                if (User.Identity.IsAuthenticated)
                {
                    var order = await _context.Order.SingleOrDefaultAsync(a => a.UserId.Equals(_userManager.GetUserId(UserClaimsPrincipal)) && a.Status == (byte)OrderStatus.Initial);
                    if (order != null)
                    {
                        if (order.LastUpdate < DateTime.Now.AddDays(-30))
                        {
                            _context.Remove(order);
                            await _context.SaveChangesAsync();
                            ViewData["Count"] = 0;
                        }
                        else
                        {
                            ViewData["Count"] = order.OrderDetails.Sum(a => a.Quantity);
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
                        var order = await _context.Order.SingleOrDefaultAsync(a => a.CookieValue.Equals(cookie) && a.Status == (byte)OrderStatus.Initial);
                        if (order != null)
                        {
                            if (order.LastUpdate < DateTime.Now.AddDays(-30))
                            {
                                _context.Remove(order);
                                await _context.SaveChangesAsync();
                                ViewData["Count"] = 0;
                            }
                            else
                            {
                                ViewData["Count"] = order.OrderDetails.Sum(a => a.Quantity);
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
            else
            {
                return View();
            }
        }
    }
}
