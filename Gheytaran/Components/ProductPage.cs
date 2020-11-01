using Gheytaran.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;
using System.Linq;
using Gheytaran.Models;
using Microsoft.AspNetCore.Identity;

namespace Gheytaran.Components
{
    public class ProductPage : ViewComponent
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ProductPage(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IViewComponentResult> InvokeAsync(string where, int? catId, int? productId)
        {
            if (where.Equals("RelatedProductSlider"))
            {
                var data = await (from a in _context.Product
                                  let b = _context.ProductVariant.Where(bb => bb.ProductId.Equals(a.Id)).OrderByDescending(a => a.Discount).FirstOrDefault()
                                  where b != null
                                  join c in _context.Size on b.SizeId equals c.Id
                                  where a.CategoryId.Equals(catId.Value) && !string.IsNullOrEmpty(a.Picture) && a.ProductVariants.Any() && a.ProductAttrs.Any()
                                  select new HomeProductV2VM
                                  {
                                      Id = a.Id,
                                      Title = a.Title,
                                      Picture = a.Picture,
                                      LastUpdate = a.LastUpdate,
                                      Size = c.Title,
                                      Variants = b
                                  }).AsNoTracking().OrderByDescending(a => a.Variants.Discount).Take(10).ToListAsync();
                return View("RelatedProductSlider", data);
            }
            else if (where.Equals("Wishlist"))
            {
                var wishItem = await _context.Wishlist.AsNoTracking().Where(a => a.UserId.Equals(_userManager.GetUserId(UserClaimsPrincipal)) && a.ProductId.Equals(productId.Value)).SingleOrDefaultAsync();
                if (wishItem != null)
                {
                    ViewData["wishItem"] = true;
                }
                else
                {
                    ViewData["wishItem"] = false;
                }
                return View("WishIcon");
            }
            else
            {
                return View("BrandSlider", await _context.Brand.AsNoTracking().Where(a => a.Status).OrderBy(a => a.Title).ToListAsync());
            }
        }
    }
}
