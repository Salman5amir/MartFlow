using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SuperShopManagement.Data;
using SuperShopManagement.Models;
using SuperShopManagement.Security;

namespace SuperShopManagement.Controllers
{
    [HasPermission("Users.View")]
    public class UsersController : Controller
    {
        private const int PageSize = 10;
        private readonly AppDbContext _db;

        public UsersController(AppDbContext db)
        {
            _db = db;
        }

        // ---------- LIST (server-side pagination + search + role filter) ----------
        public async Task<IActionResult> Index(string? search, int? roleId, int page = 1)
        {
            var query = _db.Users.Include(u => u.UserRole).AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim().ToLower();
                query = query.Where(u => u.FullName.ToLower().Contains(s)
                                      || u.Username.ToLower().Contains(s)
                                      || (u.Email != null && u.Email.ToLower().Contains(s)));
            }

            if (roleId.HasValue && roleId.Value > 0)
                query = query.Where(u => u.UserRoleId == roleId.Value);

            // 1) ask the database HOW MANY rows match
            var total = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
            page = Math.Clamp(page, 1, totalPages);

            // 2) ask the database for ONLY the rows of this page (LIMIT / OFFSET)
            var items = await query
                .OrderBy(u => u.FullName).ThenBy(u => u.Id)
                .Skip((page - 1) * PageSize)
                .Take(PageSize)
                .ToListAsync();

            var vm = new UserListViewModel
            {
                Search = search,
                RoleId = roleId,
                Roles = await _db.UserRoles.OrderBy(r => r.RoleName).ToListAsync(),
                Result = new PagedResult<User>
                {
                    Items = items,
                    Page = page,
                    PageSize = PageSize,
                    TotalCount = total
                }
            };
            return View(vm);
        }

        // ---------- CREATE ----------
        [HttpGet, HasPermission("Users.Manage")]
        public async Task<IActionResult> Create()
        {
            return View(new UserFormViewModel { Roles = await LoadRoles() });
        }

        [HttpPost, ValidateAntiForgeryToken, HasPermission("Users.Manage")]
        public async Task<IActionResult> Create(UserFormViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Password))
                ModelState.AddModelError(nameof(model.Password), "Password is required for a new user.");

            if (await _db.Users.AnyAsync(u => u.Username == model.Username))
                ModelState.AddModelError(nameof(model.Username), "This username is already taken.");

            if (!string.IsNullOrWhiteSpace(model.Email) &&
                await _db.Users.AnyAsync(u => u.Email == model.Email))
                ModelState.AddModelError(nameof(model.Email), "This email is already used.");

            if (!await _db.UserRoles.AnyAsync(r => r.Id == model.UserRoleId && r.IsActive))
                ModelState.AddModelError(nameof(model.UserRoleId), "Please select a valid role.");

            if (!ModelState.IsValid)
            {
                model.Roles = await LoadRoles();
                return View(model);
            }

            var user = new User
            {
                FullName = model.FullName.Trim(),
                Username = model.Username.Trim(),
                Email = model.Email,
                Phone = model.Phone,
                IsActive = model.IsActive,
                UserRoleId = model.UserRoleId,
                CompanyId = GetCompanyId()
            };
            user.PasswordHash = new PasswordHasher<User>().HashPassword(user, model.Password!);

            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            TempData["Success"] = $"User '{user.Username}' was created.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- EDIT ----------
        [HttpGet, HasPermission("Users.Manage")]
        public async Task<IActionResult> Edit(int id)
        {
            var user = await _db.Users.FindAsync(id);
            if (user == null) return NotFound();

            return View(new UserFormViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Username = user.Username,
                Email = user.Email,
                Phone = user.Phone,
                UserRoleId = user.UserRoleId,
                IsActive = user.IsActive,
                Roles = await LoadRoles()
            });
        }

        [HttpPost, ValidateAntiForgeryToken, HasPermission("Users.Manage")]
        public async Task<IActionResult> Edit(UserFormViewModel model)
        {
            var user = await _db.Users.FindAsync(model.Id);
            if (user == null) return NotFound();

            if (await _db.Users.AnyAsync(u => u.Username == model.Username && u.Id != model.Id))
                ModelState.AddModelError(nameof(model.Username), "This username is already taken.");

            if (!string.IsNullOrWhiteSpace(model.Email) &&
                await _db.Users.AnyAsync(u => u.Email == model.Email && u.Id != model.Id))
                ModelState.AddModelError(nameof(model.Email), "This email is already used.");

            if (!await _db.UserRoles.AnyAsync(r => r.Id == model.UserRoleId && r.IsActive))
                ModelState.AddModelError(nameof(model.UserRoleId), "Please select a valid role.");

            // Safety: you cannot lock yourself out
            if (user.Id == CurrentUserId() && (model.UserRoleId != user.UserRoleId || !model.IsActive))
                ModelState.AddModelError("", "You cannot change your own role or deactivate yourself.");

            if (!ModelState.IsValid)
            {
                model.Roles = await LoadRoles();
                return View(model);
            }

            user.FullName = model.FullName.Trim();
            user.Username = model.Username.Trim();
            user.Email = model.Email;
            user.Phone = model.Phone;
            user.UserRoleId = model.UserRoleId;
            user.IsActive = model.IsActive;

            if (!string.IsNullOrWhiteSpace(model.Password))
                user.PasswordHash = new PasswordHasher<User>().HashPassword(user, model.Password);

            await _db.SaveChangesAsync();

            TempData["Success"] = $"User '{user.Username}' was updated.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- ACTIVATE / DEACTIVATE ----------
        [HttpPost, ValidateAntiForgeryToken, HasPermission("Users.Manage")]
        public async Task<IActionResult> ToggleActive(int id, string? search, int? roleId, int page = 1)
        {
            var user = await _db.Users.FindAsync(id);
            if (user == null) return NotFound();

            if (user.Id == CurrentUserId())
            {
                TempData["Error"] = "You cannot deactivate your own account.";
            }
            else
            {
                user.IsActive = !user.IsActive;
                await _db.SaveChangesAsync();
                TempData["Success"] = $"User '{user.Username}' is now {(user.IsActive ? "active" : "inactive")}.";
            }

            return RedirectToAction(nameof(Index), new { search, roleId, page });
        }

        // ---------- helpers ----------
        private Task<List<UserRole>> LoadRoles() =>
            _db.UserRoles.Where(r => r.IsActive).OrderBy(r => r.RoleName).ToListAsync();

        private int CurrentUserId() =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

        private int GetCompanyId() =>
            int.TryParse(User.FindFirstValue("CompanyId"), out var id) ? id : _db.Companies.First().Id;
    }
}