using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmacyManagementSystem.Data;
using PharmacyManagementSystem.Models;
using System.Diagnostics;

namespace PharmacyManagementSystem.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // Check if user is logged in
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "Auth");
            }

            // Dashboard data
            var today = DateTime.Today;
            var todaySales = await _context.Sales
                .Where(s => s.SaleDate.Date == today)
                .SumAsync(s => s.NetAmount);

            var lowStockMedicines = await _context.Medicines
                .Where(m => m.IsActive && m.Quantity < 10)
                .CountAsync();

            var expiringMedicines = await _context.Medicines
                .Where(m => m.IsActive && m.ExpiryDate <= DateTime.Now.AddDays(30) && m.ExpiryDate > DateTime.Now)
                .CountAsync();

            var expiredMedicines = await _context.Medicines
                .Where(m => m.IsActive && m.ExpiryDate < DateTime.Now)
                .CountAsync();

            var totalMedicines = await _context.Medicines
                .Where(m => m.IsActive)
                .CountAsync();

            var recentSales = await _context.Sales
                .Include(s => s.User)
                .OrderByDescending(s => s.SaleDate)
                .Take(5)
                .ToListAsync();

            ViewBag.TodaySales = todaySales;
            ViewBag.LowStockCount = lowStockMedicines;
            ViewBag.ExpiringCount = expiringMedicines;
            ViewBag.ExpiredCount = expiredMedicines;
            ViewBag.TotalMedicines = totalMedicines;
            ViewBag.RecentSales = recentSales;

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
    }

    public class ErrorViewModel
    {
        public string? RequestId { get; set; }
        public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
    }
}