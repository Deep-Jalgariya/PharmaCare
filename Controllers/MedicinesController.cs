using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmacyManagementSystem.Data;
using PharmacyManagementSystem.Models;

namespace PharmacyManagementSystem.Controllers
{
    public class MedicinesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public MedicinesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Medicines
        public async Task<IActionResult> Index(string searchString, string category, string stockStatus)
        {
            // Check if user is logged in
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "Auth");
            }

            var medicines = _context.Medicines.Where(m => m.IsActive);

            // Search by name or company
            if (!string.IsNullOrEmpty(searchString))
            {
                medicines = medicines.Where(m => m.MedicineName.Contains(searchString) || 
                                               m.CompanyName.Contains(searchString));
            }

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

            ViewBag.SearchString = searchString;
            ViewBag.Category = category;
            ViewBag.StockStatus = stockStatus;
            ViewBag.Categories = await _context.Medicines
                .Where(m => m.IsActive)
                .Select(m => m.Category)
                .Distinct()
                .ToListAsync();

            return View(medicineList);
        }

        // GET: Medicines/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var medicine = await _context.Medicines
                .FirstOrDefaultAsync(m => m.MedicineId == id && m.IsActive);
            
            if (medicine == null)
            {
                return NotFound();
            }

            return View(medicine);
        }

        // GET: Medicines/Create
        public IActionResult Create()
        {
            // Only admin can create medicines
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "Admin")
            {
                return RedirectToAction("Index");
            }

            return View();
        }

        // POST: Medicines/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("MedicineName,Category,CompanyName,PurchasePrice,MRP,GSTPercent,Quantity,ExpiryDate")] Medicine medicine)
        {
            // Only admin can create medicines
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "Admin")
            {
                return RedirectToAction("Index");
            }

            if (ModelState.IsValid)
            {
                // Validate that MRP is greater than Purchase Price
                if (medicine.MRP <= medicine.PurchasePrice)
                {
                    ModelState.AddModelError("MRP", "MRP must be greater than Purchase Price.");
                    return View(medicine);
                }

                try
                {
                    medicine.CreatedDate = DateTime.Now;
                    medicine.IsActive = true;
                    
                    _context.Add(medicine);
                    await _context.SaveChangesAsync();
                    
                    TempData["Success"] = "Medicine added successfully.";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Error adding medicine. Please try again.");
                    return View(medicine);
                }
            }
            return View(medicine);
        }

        // GET: Medicines/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            // Only admin can edit medicines
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "Admin")
            {
                return RedirectToAction("Index");
            }

            if (id == null)
            {
                return NotFound();
            }

            var medicine = await _context.Medicines.FindAsync(id);
            if (medicine == null || !medicine.IsActive)
            {
                return NotFound();
            }
            return View(medicine);
        }

        // POST: Medicines/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("MedicineId,MedicineName,Category,CompanyName,PurchasePrice,MRP,GSTPercent,Quantity,ExpiryDate,CreatedDate,IsActive")] Medicine medicine)
        {
            // Only admin can edit medicines
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "Admin")
            {
                return RedirectToAction("Index");
            }

            if (id != medicine.MedicineId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // Validate that MRP is greater than Purchase Price
                    if (medicine.MRP <= medicine.PurchasePrice)
                    {
                        ModelState.AddModelError("MRP", "MRP must be greater than Purchase Price.");
                        return View(medicine);
                    }

                    _context.Update(medicine);
                    await _context.SaveChangesAsync();
                    
                    TempData["Success"] = "Medicine updated successfully.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!MedicineExists(medicine.MedicineId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            return View(medicine);
        }

        // GET: Medicines/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            // Only admin can delete medicines
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "Admin")
            {
                return RedirectToAction("Index");
            }

            if (id == null)
            {
                return NotFound();
            }

            var medicine = await _context.Medicines
                .FirstOrDefaultAsync(m => m.MedicineId == id && m.IsActive);
            if (medicine == null)
            {
                return NotFound();
            }

            return View(medicine);
        }

        // POST: Medicines/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            // Only admin can delete medicines
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "Admin")
            {
                return RedirectToAction("Index");
            }

            try
            {
                var medicine = await _context.Medicines.FindAsync(id);
                if (medicine != null)
                {
                    // Check if medicine is used in any sales or purchases
                    var hasTransactions = await _context.SaleItems.AnyAsync(si => si.MedicineId == id) ||
                                         await _context.PurchaseItems.AnyAsync(pi => pi.MedicineId == id);

                    if (hasTransactions)
                    {
                        // Soft delete to maintain referential integrity
                        medicine.IsActive = false;
                        _context.Update(medicine);
                        TempData["Success"] = "Medicine deactivated successfully (has transaction history).";
                    }
                    else
                    {
                        // Hard delete if no transactions
                        _context.Medicines.Remove(medicine);
                        TempData["Success"] = "Medicine deleted successfully.";
                    }
                    
                    await _context.SaveChangesAsync();
                }
                else
                {
                    TempData["Error"] = "Medicine not found.";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error deleting medicine. Please try again.";
            }

            return RedirectToAction(nameof(Index));
        }

        // AJAX: Search medicines for billing
        [HttpGet]
        public async Task<IActionResult> SearchMedicines(string term)
        {
            try
            {
                if (string.IsNullOrEmpty(term))
                {
                    return Json(new List<object>());
                }

                var medicines = await _context.Medicines
                    .Where(m => m.IsActive && m.Quantity > 0 && m.ExpiryDate > DateTime.Now &&
                               (m.MedicineName.Contains(term) || m.CompanyName.Contains(term)))
                    .Select(m => new
                    {
                        id = m.MedicineId,
                        name = m.MedicineName,
                        company = m.CompanyName,
                        mrp = m.MRP,
                        gst = m.GSTPercent,
                        stock = m.Quantity
                    })
                    .Take(10)
                    .ToListAsync();

                return Json(medicines);
            }
            catch (Exception ex)
            {
                // Log the error and return empty result
                Console.WriteLine($"Error in SearchMedicines: {ex.Message}");
                return Json(new List<object>());
            }
        }

        private bool MedicineExists(int id)
        {
            return _context.Medicines.Any(e => e.MedicineId == id && e.IsActive);
        }
    }
}