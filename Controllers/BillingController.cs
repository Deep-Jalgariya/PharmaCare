using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmacyManagementSystem.Data;
using PharmacyManagementSystem.Models;
using System.Text.Json;

namespace PharmacyManagementSystem.Controllers
{
    public class BillingController : Controller
    {
        private readonly ApplicationDbContext _context;

        public BillingController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Billing/CreateBill
        public async Task<IActionResult> CreateBill()
        {
            // Check if user is logged in
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "Auth");
            }

            // Check if any medicines exist
            var medicineCount = await _context.Medicines.CountAsync(m => m.IsActive && m.Quantity > 0);
            if (medicineCount == 0)
            {
                TempData["Error"] = "No medicines available for billing. Please add medicines first.";
                return RedirectToAction("Index", "Medicines");
            }

            // Generate bill number
            var lastBill = await _context.Sales
                .OrderByDescending(s => s.SaleId)
                .FirstOrDefaultAsync();

            var billNumber = GenerateBillNumber(lastBill?.BillNumber);
            ViewBag.BillNumber = billNumber;

            return View();
        }

        // POST: Billing/CreateBill
        [HttpPost]
        public async Task<IActionResult> CreateBill([FromForm] string billItems, [FromForm] string customerName, [FromForm] string customerPhone, [FromForm] string notes)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var userId = HttpContext.Session.GetInt32("UserId");
                if (userId == null)
                {
                    return Json(new { success = false, message = "User not logged in" });
                }

                if (string.IsNullOrEmpty(billItems))
                {
                    return Json(new { success = false, message = "Please add items to the bill." });
                }

                Console.WriteLine($"Received billItems: {billItems}");

                var items = JsonSerializer.Deserialize<List<BillItem>>(billItems, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
                if (items == null || !items.Any())
                {
                    return Json(new { success = false, message = "Please add items to the bill." });
                }

                Console.WriteLine($"Parsed {items.Count} items");
                foreach (var item in items)
                {
                    Console.WriteLine($"Item: ID={item.MedicineId}, Name={item.MedicineName}, Qty={item.Quantity}");
                }

                // Get all medicines at once to avoid multiple database calls
                var medicineIds = items.Select(i => i.MedicineId).ToList();
                var medicines = await _context.Medicines
                    .Where(m => medicineIds.Contains(m.MedicineId) && m.IsActive)
                    .ToListAsync();

                Console.WriteLine($"Found {medicines.Count} medicines for {medicineIds.Count} requested items");
                foreach (var med in medicines)
                {
                    Console.WriteLine($"Medicine: ID={med.MedicineId}, Name={med.MedicineName}, Stock={med.Quantity}");
                }

                // Validate stock availability
                foreach (var item in items)
                {
                    var medicine = medicines.FirstOrDefault(m => m.MedicineId == item.MedicineId);
                    if (medicine == null)
                    {
                        Console.WriteLine($"Medicine not found: ID {item.MedicineId}");
                        return Json(new { success = false, message = $"Medicine with ID {item.MedicineId} not found." });
                    }

                    if (medicine.Quantity < item.Quantity)
                    {
                        return Json(new { success = false, message = $"Insufficient stock for {medicine.MedicineName}. Available: {medicine.Quantity}" });
                    }

                    if (medicine.ExpiryDate < DateTime.Now)
                    {
                        return Json(new { success = false, message = $"Medicine {medicine.MedicineName} has expired." });
                    }
                }

                // Generate bill number
                var lastBill = await _context.Sales
                    .OrderByDescending(s => s.SaleId)
                    .FirstOrDefaultAsync();
                var billNumber = GenerateBillNumber(lastBill?.BillNumber);

                Console.WriteLine($"Generated bill number: {billNumber}");

                // Calculate totals
                decimal totalAmount = 0;
                decimal gstAmount = 0;

                foreach (var item in items)
                {
                    var itemTotal = item.Price * item.Quantity;
                    var itemGst = (itemTotal * item.GST) / 100;
                    totalAmount += itemTotal;
                    gstAmount += itemGst;
                }

                var netAmount = totalAmount + gstAmount;

                Console.WriteLine($"Totals - Amount: {totalAmount}, GST: {gstAmount}, Net: {netAmount}");

                // Create sale
                var sale = new Sale
                {
                    BillNumber = billNumber,
                    SaleDate = DateTime.Now,
                    TotalAmount = totalAmount,
                    GSTAmount = gstAmount,
                    NetAmount = netAmount,
                    UserId = userId.Value,
                    CustomerName = customerName,
                    CustomerPhone = customerPhone,
                    Notes = notes
                };

                _context.Sales.Add(sale);
                await _context.SaveChangesAsync();

                Console.WriteLine($"Created sale with ID: {sale.SaleId}");

                // Create sale items and update stock
                foreach (var item in items)
                {
                    var saleItem = new SaleItem
                    {
                        SaleId = sale.SaleId,
                        MedicineId = item.MedicineId,
                        Quantity = item.Quantity,
                        Price = item.Price,
                        GST = item.GST,
                        TotalPrice = (item.Price * item.Quantity) + ((item.Price * item.Quantity * item.GST) / 100)
                    };

                    _context.SaleItems.Add(saleItem);

                    // Update medicine stock using the pre-loaded medicines
                    var medicine = medicines.FirstOrDefault(m => m.MedicineId == item.MedicineId);
                    if (medicine != null)
                    {
                        var oldQuantity = medicine.Quantity;
                        medicine.Quantity -= item.Quantity;
                        _context.Update(medicine);
                        Console.WriteLine($"Updated stock for {medicine.MedicineName}: {oldQuantity} -> {medicine.Quantity}");
                    }
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                Console.WriteLine("Bill created successfully");

                return Json(new { 
                    success = true, 
                    message = "Bill created successfully.", 
                    redirectUrl = Url.Action("Invoice", new { id = sale.SaleId }) 
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                Console.WriteLine($"Error creating bill: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
                return Json(new { success = false, message = "Error creating bill: " + ex.Message });
            }
        }

        // GET: Billing/Invoice/5
        public async Task<IActionResult> Invoice(int id)
        {
            var sale = await _context.Sales
                .Include(s => s.User)
                .Include(s => s.SaleItems)
                .ThenInclude(si => si.Medicine)
                .FirstOrDefaultAsync(s => s.SaleId == id);

            if (sale == null)
            {
                return NotFound();
            }

            return View(sale);
        }

        // GET: Billing/SalesList
        public async Task<IActionResult> SalesList(DateTime? fromDate, DateTime? toDate, string billNumber)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "Auth");
            }

            var sales = _context.Sales.Include(s => s.User).AsQueryable();

            // Filter by date range
            if (fromDate.HasValue)
            {
                sales = sales.Where(s => s.SaleDate.Date >= fromDate.Value.Date);
            }

            if (toDate.HasValue)
            {
                sales = sales.Where(s => s.SaleDate.Date <= toDate.Value.Date);
            }

            // Filter by bill number
            if (!string.IsNullOrEmpty(billNumber))
            {
                sales = sales.Where(s => s.BillNumber.Contains(billNumber));
            }

            var salesList = await sales
                .OrderByDescending(s => s.SaleDate)
                .ToListAsync();

            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
            ViewBag.BillNumber = billNumber;

            return View(salesList);
        }

        private string GenerateBillNumber(string? lastBillNumber)
        {
            var today = DateTime.Now.ToString("yyyyMMdd");
            
            if (string.IsNullOrEmpty(lastBillNumber) || !lastBillNumber.StartsWith(today))
            {
                return $"{today}001";
            }

            var lastNumber = int.Parse(lastBillNumber.Substring(8));
            var newNumber = lastNumber + 1;
            
            return $"{today}{newNumber:D3}";
        }
    }

    public class BillItem
    {
        public int MedicineId { get; set; }
        public string MedicineName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal Price { get; set; }
        public decimal GST { get; set; }
    }
}