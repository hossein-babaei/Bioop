using System.Threading.Tasks;
using Bioop.Data;
using Microsoft.AspNetCore.Mvc;

namespace Bioop.Controllers
{
    public class PrintController : Controller
    {
        private readonly BioopContext db;

        public PrintController(BioopContext bioopContext)
        {
            db = bioopContext;
        }

        public async Task<IActionResult> SalesInvoice(string id)
        {
            return View(await db.Order.FindAsync(id));
        }
    }
}
