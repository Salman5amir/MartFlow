using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SuperShopManagement.Data;
using SuperShopManagement.Models;

namespace SuperShopManagement.Controllers
{
    public class AccountController : Controller
    {
        private readonly AppDbContext _db;

        private const int MaxFailedLogins = 5;
        private const int LockoutMinutes = 15;

        public AccountController(AppDbContext db)
        {
            _db = db;
        }

        // ---------- LOGIN ----------
        [AllowAnonymous, HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");

            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [AllowAnonymous, HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            if (!ModelState.IsValid) return View(model);

            var user = await _db.Users
                .Include(u => u.UserRole)
                .FirstOrDefaultAsync(u => u.Username == model.Username && u.IsActive);

            // Locked out?
            if (user != null && user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTime.UtcNow)
            {
                var minutes = Math.Max(1, (int)Math.Ceiling((user.LockoutEnd.Value - DateTime.UtcNow).TotalMinutes));
                ModelState.AddModelError("", $"Too many failed attempts. Try again in {minutes} minute(s).");
                return View(model);
            }

            var passwordOk = user != null && user.UserRole != null && user.UserRole.IsActive &&
                new PasswordHasher<User>().VerifyHashedPassword(user, user.PasswordHash, model.Password)
                    != PasswordVerificationResult.Failed;

            if (!passwordOk)
            {
                if (user != null)
                {
                    user.FailedLoginCount++;
                    if (user.FailedLoginCount >= MaxFailedLogins)
                    {
                        user.LockoutEnd = DateTime.UtcNow.AddMinutes(LockoutMinutes);
                        user.FailedLoginCount = 0;
                    }
                    await _db.SaveChangesAsync();
                }
                ModelState.AddModelError("", "Invalid username or password.");
                return View(model);
            }

            // Success: clear the counters
            if (user!.FailedLoginCount != 0 || user.LockoutEnd != null)
            {
                user.FailedLoginCount = 0;
                user.LockoutEnd = null;
                await _db.SaveChangesAsync();
            }

            await SignInUser(user, user.UserRole!.RoleName, model.RememberMe);

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Index", "Home");
        }

        // ---------- REGISTER (customers only) ----------
        [AllowAnonymous, HttpGet]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");

            return View();
        }

        [AllowAnonymous, HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            if (await _db.Users.AnyAsync(u => u.Username == model.Username))
                ModelState.AddModelError(nameof(model.Username), "This username is already taken.");

            if (await _db.Users.AnyAsync(u => u.Email == model.Email))
                ModelState.AddModelError(nameof(model.Email), "This email is already registered.");

            if (!ModelState.IsValid) return View(model);

            // Public registration ALWAYS creates a Customer. Staff roles are set by an Admin.
            var customerRole = await _db.UserRoles.FirstAsync(r => r.RoleName == "Customer");
            var company = await _db.Companies.FirstAsync();

            var user = new User
            {
                FullName = model.FullName,
                Username = model.Username,
                Email = model.Email,
                Phone = model.Phone,
                CompanyId = company.Id,
                UserRoleId = customerRole.Id
            };
            user.PasswordHash = new PasswordHasher<User>().HashPassword(user, model.Password);

            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            await SignInUser(user, customerRole.RoleName, model.RememberMe);
            return RedirectToAction("Index", "Home");
        }

        // ---------- CHANGE PASSWORD (any signed-in user) ----------
        [HttpGet]
        public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var id = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : 0;
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id && u.IsActive);
            if (user == null) return RedirectToAction("Login");

            var hasher = new PasswordHasher<User>();
            if (hasher.VerifyHashedPassword(user, user.PasswordHash, model.CurrentPassword) == PasswordVerificationResult.Failed)
            {
                ModelState.AddModelError(nameof(model.CurrentPassword), "The current password is not correct.");
                return View(model);
            }

            user.PasswordHash = hasher.HashPassword(user, model.NewPassword);
            await _db.SaveChangesAsync();

            ViewBag.Done = true;
            return View(new ChangePasswordViewModel());
        }

        // ---------- LOGOUT / ACCESS DENIED ----------
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }

        public IActionResult AccessDenied()
        {
            return View();
        }

        // ---------- helper ----------
        private async Task SignInUser(User user, string roleName, bool rememberMe)
        {
            var permissionCodes = await _db.RolePermissions
                .Where(rp => rp.RoleId == user.UserRoleId)
                .Select(rp => rp.Permission!.Code)
                .ToListAsync();

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim("Username", user.Username),
                new Claim(ClaimTypes.Role, roleName),
                new Claim("CompanyId", user.CompanyId.ToString())
            };
            claims.AddRange(permissionCodes.Select(code => new Claim("Permission", code)));

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

            var props = new AuthenticationProperties
            {
                IsPersistent = rememberMe,                                   // survives closing the browser
                ExpiresUtc = rememberMe ? DateTimeOffset.UtcNow.AddDays(30) : null
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity),
                props);
        }
    }
}