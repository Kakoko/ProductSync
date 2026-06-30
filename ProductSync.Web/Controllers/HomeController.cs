using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductSync.Data;
using ProductSync.Web.Models;
using ProductSync.Web.Models.ViewModels;
using System.Diagnostics;

namespace ProductSync.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _context;

        public HomeController(AppDbContext context)
            => _context = context;

        public async Task<IActionResult> Index()
        {
            var vm = new DashboardViewModel
            {
                TotalProducts =
                    await _context.Products.CountAsync(),
                ActiveProducts =
                    await _context.Products.CountAsync(p => p.IsActive),
                InactiveProducts =
                    await _context.Products.CountAsync(p => !p.IsActive),
                AveragePrice = await _context.Products.AnyAsync()
                    ? await _context.Products.AverageAsync(p => p.Price)
                    : 0,
                TotalPriceHistoryRecords =
                    await _context.PriceHistories.CountAsync()
            };
            return View(vm);


        }

        [HttpPost]
        public async Task<IActionResult> ResetDatabase()
        {
            await _context.PriceHistories.ExecuteDeleteAsync();
            await _context.Products.ExecuteDeleteAsync();
            TempData["Success"] =
                "Database reset. Ready for a fresh benchmark.";
            return RedirectToAction(nameof(Index));
        }

    }
}
