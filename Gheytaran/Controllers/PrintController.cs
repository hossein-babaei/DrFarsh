using System.Threading.Tasks;
using Gheytaran.Data;
using Microsoft.AspNetCore.Mvc;

namespace Gheytaran.Controllers
{
    public class PrintController : Controller
    {
        private readonly ApplicationDbContext db;

        public PrintController(ApplicationDbContext dbContext)
        {
            db = dbContext;
        }

        public async Task<IActionResult> SalesInvoice(string id)
        {
            return View(await db.Order.FindAsync(id));
        }
    }
}
