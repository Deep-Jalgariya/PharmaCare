using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmacyManagementSystem.Data;
using PharmacyManagementSystem.Models;
using BCrypt.Net;

namespace PharmacyManagementSystem.Controllers
{
    public class AuthController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AuthController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Login()
        {
            try
            {
                // Check if any admin exists, if not redirect to register
                var adminExists = await _context.Users.AnyAsync(u => u.Role == "Admin" && u.IsActive);
                if (!adminExists)
                {
                    TempData["Info"] = "No admin account found. Please create the first admin account.";
                    return RedirectToAction("Register");
                }

                return View();
            }
            catch (Exception ex)
            {
                // Database connection issue
                ViewBag.Error = "Database connection error. Please check your database configuration.";
                return View();
            }
        }

        [HttpPost]
        public async Task<IActionResult> Login(string email, string password)
        {
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                ViewBag.Error = "Email and password are required.";
                return View();
            }

            try
            {
                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.Email == email && u.IsActive);

                if (user == null || !BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
                {
                    ViewBag.Error = "Invalid email or password.";
                    return View();
                }

                // Set session
                HttpContext.Session.SetInt32("UserId", user.UserId);
                HttpContext.Session.SetString("UserName", user.Name);
                HttpContext.Session.SetString("UserRole", user.Role);

                return RedirectToAction("Index", "Home");
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Login failed. Please try again.";
                return View();
            }
        }

        [HttpGet]
        public async Task<IActionResult> Register()
        {
            try
            {
                // Only allow registration if no admin exists
                var adminExists = await _context.Users.AnyAsync(u => u.Role == "Admin" && u.IsActive);
                if (adminExists)
                {
                    return RedirectToAction("Login");
                }

                return View();
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Database connection error. Please check your database configuration.";
                return View();
            }
        }

        [HttpPost]
        public async Task<IActionResult> Register(string name, string email, string password, string confirmPassword)
        {
            try
            {
                // Only allow registration if no admin exists
                var adminExists = await _context.Users.AnyAsync(u => u.Role == "Admin" && u.IsActive);
                if (adminExists)
                {
                    return RedirectToAction("Login");
                }

                if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(email) || 
                    string.IsNullOrEmpty(password) || string.IsNullOrEmpty(confirmPassword))
                {
                    ViewBag.Error = "All fields are required.";
                    return View();
                }

                if (password != confirmPassword)
                {
                    ViewBag.Error = "Passwords do not match.";
                    return View();
                }

                if (password.Length < 6)
                {
                    ViewBag.Error = "Password must be at least 6 characters long.";
                    return View();
                }

                // Check if email already exists
                var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
                if (existingUser != null)
                {
                    ViewBag.Error = "Email already exists.";
                    return View();
                }

                // Create first admin user
                var user = new User
                {
                    Name = name,
                    Email = email,
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
                    Role = "Admin",
                    CreatedDate = DateTime.Now,
                    IsActive = true
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Admin account created successfully. Please login with your credentials.";
                return RedirectToAction("Login");
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Error creating admin account. Please try again.";
                return View();
            }
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult CreateStaff()
        {
            // Only admin can create staff
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> CreateStaff(string name, string email, string password, string confirmPassword)
        {
            // Only admin can create staff
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(email) || 
                string.IsNullOrEmpty(password) || string.IsNullOrEmpty(confirmPassword))
            {
                ViewBag.Error = "All fields are required.";
                return View();
            }

            if (password != confirmPassword)
            {
                ViewBag.Error = "Passwords do not match.";
                return View();
            }

            if (password.Length < 6)
            {
                ViewBag.Error = "Password must be at least 6 characters long.";
                return View();
            }

            // Check if email already exists
            var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (existingUser != null)
            {
                ViewBag.Error = "Email already exists.";
                return View();
            }

            try
            {
                // Create staff user
                var user = new User
                {
                    Name = name,
                    Email = email,
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
                    Role = "Staff",
                    CreatedDate = DateTime.Now,
                    IsActive = true
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                ViewBag.Success = "Staff account created successfully.";
                return View();
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Error creating staff account: " + ex.Message;
                return View();
            }
        }

        // GET: Auth/ManageStaff
        [HttpGet]
        public async Task<IActionResult> ManageStaff()
        {
            // Only admin can manage staff
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            var staffUsers = await _context.Users
                .Where(u => u.Role == "Staff" && u.IsActive)
                .OrderBy(u => u.Name)
                .ToListAsync();

            return View(staffUsers);
        }

        // POST: Auth/DeleteStaff
        [HttpPost]
        public async Task<IActionResult> DeleteStaff(int userId)
        {
            // Only admin can delete staff
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "Admin")
            {
                return Json(new { success = false, message = "Unauthorized access." });
            }

            try
            {
                var user = await _context.Users.FindAsync(userId);
                if (user == null)
                {
                    return Json(new { success = false, message = "User not found." });
                }

                if (user.Role == "Admin")
                {
                    return Json(new { success = false, message = "Cannot delete admin users." });
                }

                // Check if user has any sales records
                var hasSales = await _context.Sales.AnyAsync(s => s.UserId == userId);
                if (hasSales)
                {
                    // Soft delete to maintain referential integrity
                    user.IsActive = false;
                    _context.Update(user);
                }
                else
                {
                    // Hard delete if no sales records
                    _context.Users.Remove(user);
                }

                await _context.SaveChangesAsync();
                return Json(new { success = true, message = "Staff member deleted successfully." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error deleting staff: " + ex.Message });
            }
        }
    }
}