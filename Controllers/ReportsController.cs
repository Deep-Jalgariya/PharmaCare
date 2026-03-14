using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmacyManagementSystem.Data;

namespace PharmacyManagementSystem.Controllers
{
    public class ReportsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ReportsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Reports
        public IActionResult Index()
        {
            // Check if user is logged in
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "Auth");
            }

            return View();
        }

        // GET: Reports/DailySales
        public async Task<IActionResult> DailySales(DateTime? date)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "Auth");
            }

            var selectedDate = date ?? DateTime.Today;

            var sales = await _context.Sales
                .Include(s => s.User)
                .Include(s => s.SaleItems)
                .ThenInclude(si => si.Medicine)
                .Where(s => s.SaleDate.Date == selectedDate.Date)
                .OrderByDescending(s => s.SaleDate)
                .ToListAsync();

            var totalSales = sales.Sum(s => s.NetAmount);
            var totalGST = sales.Sum(s => s.GSTAmount);
            var totalBills = sales.Count;

            ViewBag.SelectedDate = selectedDate;
            ViewBag.TotalSales = totalSales;
            ViewBag.TotalGST = totalGST;
            ViewBag.TotalBills = totalBills;

            return View(sales);
        }

        // GET: Reports/MonthlySales
        public async Task<IActionResult> MonthlySales(int? year, int? month)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "Auth");
            }

            var selectedYear = year ?? DateTime.Now.Year;
            var selectedMonth = month ?? DateTime.Now.Month;

            var startDate = new DateTime(selectedYear, selectedMonth, 1);
            var endDate = startDate.AddMonths(1).AddDays(-1);

            var sales = await _context.Sales
                .Include(s => s.User)
                .Where(s => s.SaleDate.Date >= startDate.Date && s.SaleDate.Date <= endDate.Date)
                .OrderByDescending(s => s.SaleDate)
                .ToListAsync();

            // Group by date for daily breakdown
            var dailySales = sales
                .GroupBy(s => s.SaleDate.Date)
                .Select(g => new
                {
                    Date = g.Key,
                    TotalSales = g.Sum(s => s.NetAmount),
                    TotalBills = g.Count(),
                    TotalGST = g.Sum(s => s.GSTAmount)
                })
                .OrderBy(x => x.Date)
                .ToList();

            var totalSales = sales.Sum(s => s.NetAmount);
            var totalGST = sales.Sum(s => s.GSTAmount);
            var totalBills = sales.Count;

            ViewBag.SelectedYear = selectedYear;
            ViewBag.SelectedMonth = selectedMonth;
            ViewBag.MonthName = new DateTime(selectedYear, selectedMonth, 1).ToString("MMMM yyyy");
            ViewBag.TotalSales = totalSales;
            ViewBag.TotalGST = totalGST;
            ViewBag.TotalBills = totalBills;
            ViewBag.DailySales = dailySales;

            return View(sales);
        }

        // GET: Reports/PurchaseReport
        public async Task<IActionResult> PurchaseReport(DateTime? fromDate, DateTime? toDate)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "Auth");
            }

            var startDate = fromDate ?? DateTime.Today.AddDays(-30);
            var endDate = toDate ?? DateTime.Today;

            var purchases = await _context.Purchases
                .Include(p => p.PurchaseItems)
                .ThenInclude(pi => pi.Medicine)
                .Where(p => p.PurchaseDate.Date >= startDate.Date && p.PurchaseDate.Date <= endDate.Date)
                .OrderByDescending(p => p.PurchaseDate)
                .ToListAsync();

            var totalPurchases = purchases.Sum(p => p.TotalAmount);
            var totalItems = purchases.SelectMany(p => p.PurchaseItems).Sum(pi => pi.Quantity);

            ViewBag.FromDate = startDate;
            ViewBag.ToDate = endDate;
            ViewBag.TotalPurchases = totalPurchases;
            ViewBag.TotalItems = totalItems;

            return View(purchases);
        }

        // GET: Reports/ProfitReport
        public async Task<IActionResult> ProfitReport(DateTime? fromDate, DateTime? toDate)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "Auth");
            }

            var startDate = fromDate ?? DateTime.Today.AddDays(-30);
            var endDate = toDate ?? DateTime.Today;

            // Get sales data
            var sales = await _context.Sales
                .Include(s => s.SaleItems)
                .ThenInclude(si => si.Medicine)
                .Where(s => s.SaleDate.Date >= startDate.Date && s.SaleDate.Date <= endDate.Date)
                .ToListAsync();

            // Calculate profit for each sale item
            var profitData = new List<ProfitItem>();
            decimal totalRevenue = 0;
            decimal totalCost = 0;
            decimal totalProfit = 0;

            foreach (var sale in sales)
            {
                foreach (var saleItem in sale.SaleItems)
                {
                    var revenue = saleItem.TotalPrice;
                    var cost = saleItem.Medicine.PurchasePrice * saleItem.Quantity;
                    var profit = revenue - cost;

                    profitData.Add(new ProfitItem
                    {
                        Date = sale.SaleDate,
                        BillNumber = sale.BillNumber,
                        MedicineName = saleItem.Medicine.MedicineName,
                        Quantity = saleItem.Quantity,
                        Revenue = revenue,
                        Cost = cost,
                        Profit = profit,
                        ProfitMargin = revenue > 0 ? (profit / revenue) * 100 : 0
                    });

                    totalRevenue += revenue;
                    totalCost += cost;
                    totalProfit += profit;
                }
            }

            var overallProfitMargin = totalRevenue > 0 ? (totalProfit / totalRevenue) * 100 : 0;

            ViewBag.FromDate = startDate;
            ViewBag.ToDate = endDate;
            ViewBag.TotalRevenue = totalRevenue;
            ViewBag.TotalCost = totalCost;
            ViewBag.TotalProfit = totalProfit;
            ViewBag.OverallProfitMargin = overallProfitMargin;

            return View(profitData);
        }

        // GET: Reports/StockReport
        public async Task<IActionResult> StockReport(string category, string stockStatus)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "Auth");
            }

            var medicines = _context.Medicines.Where(m => m.IsActive);

            // Filter by category
            if (!string.IsNullOrEmpty(category))
            {
                medicines = medicines.Where(m => m.Category == category);
            }

            // Filter by stock status
            if (!string.IsNullOrEmpty(stockStatus))
            {
                switch (stockStatus)
                {
                    case "low":
                        medicines = medicines.Where(m => m.Quantity < 10);
                        break;
                    case "out":
                        medicines = medicines.Where(m => m.Quantity == 0);
                        break;
                    case "expired":
                        medicines = medicines.Where(m => m.ExpiryDate < DateTime.Now);
                        break;
                    case "expiring":
                        medicines = medicines.Where(m => m.ExpiryDate <= DateTime.Now.AddDays(30) && m.ExpiryDate > DateTime.Now);
                        break;
                }
            }

            var medicineList = await medicines.OrderBy(m => m.MedicineName).ToListAsync();

            var totalMedicines = medicineList.Count;
            var totalStockValue = medicineList.Sum(m => m.Quantity * m.PurchasePrice);
            var lowStockCount = medicineList.Count(m => m.Quantity < 10);
            var expiredCount = medicineList.Count(m => m.ExpiryDate < DateTime.Now);
            var expiringCount = medicineList.Count(m => m.ExpiryDate <= DateTime.Now.AddDays(30) && m.ExpiryDate > DateTime.Now);

            ViewBag.Category = category;
            ViewBag.StockStatus = stockStatus;
            ViewBag.TotalMedicines = totalMedicines;
            ViewBag.TotalStockValue = totalStockValue;
            ViewBag.LowStockCount = lowStockCount;
            ViewBag.ExpiredCount = expiredCount;
            ViewBag.ExpiringCount = expiringCount;
            ViewBag.Categories = await _context.Medicines
                .Where(m => m.IsActive)
                .Select(m => m.Category)
                .Distinct()
                .ToListAsync();

            return View(medicineList);
        }
    }

    public class ProfitItem
    {
        public DateTime Date { get; set; }
        public string BillNumber { get; set; } = string.Empty;
        public string MedicineName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal Revenue { get; set; }
        public decimal Cost { get; set; }
        public decimal Profit { get; set; }
        public decimal ProfitMargin { get; set; }
    }
}