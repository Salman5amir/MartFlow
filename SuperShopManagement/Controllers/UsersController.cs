using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SuperShopManagement.Data;
using SuperShopManagement.Helpers;
using SuperShopManagement.Models;
using SuperShopManagement.Security;

namespace SuperShopManagement.Controllers
{
    [HasPermission("Users.View")]
    public class UsersController : Controller
    {
        private const int MaxExportRows = 50000;
        private readonly AppDbContext _db;

        public UsersController(AppDbContext db)
        {
            _db = db;
        }

        // ---------- PAGE (the grid loads its own data) ----------
        public async Task<IActionResult> Index()
        {
            return View(new UserListViewModel
            {
                Roles = await _db.UserRoles.OrderBy(r => r.RoleName).ToListAsync()
            });
        }

        // ---------- GRID DATA (server-side pagination, sort, search, filter) ----------
        [HttpGet]
        public async Task<IActionResult> GetData(string? search, int? roleId, string? sort, string? dir,
                                                 int page = 1, int size = 10)
        {
            size = Math.Clamp(size, 1, 100);

            var query = BuildQuery(search, roleId);

            var total = await query.CountAsync();
            var lastPage = Math.Max(1, (int)Math.Ceiling(total / (double)size));
            page = Math.Clamp(page, 1, lastPage);

            var rows = await ApplySort(query, sort, dir)
                .Skip((page - 1) * size)
                .Take(size)
                .Select(u => new
                {
                    u.Id,
                    u.FullName,
                    u.Username,
                    u.Email,
                    u.Phone,
                    Role = u.UserRole!.RoleName,
                    u.IsActive,
                    u.CreatedAt
                })
                .ToListAsync();

            var data = rows.Select(u => new
            {
                id = u.Id,
                fullName = u.FullName,
                username = u.Username,
                email = u.Email,
                phone = u.Phone,
                role = u.Role,
                isActive = u.IsActive,
                createdAt = u.CreatedAt.ToLocalTime().ToString("yyyy-MM-dd")
            });

            // Tabulator reads "last_page" (number of pages), "last_row" (total rows) and "data"
            return Json(new { last_page = lastPage, last_row = total, data });
        }

        // ---------- EXPORT (all rows that match the current search/filter/sort) ----------
        private static readonly string[] ExportHeaders =
            { "Name", "Username", "Email", "Phone", "Role", "Status", "Created" };

        private async Task<List<string?[]>> LoadExportRows(string? search, int? roleId, string? sort, string? dir)
        {
            var list = await ApplySort(BuildQuery(search, roleId), sort, dir)
                .Take(MaxExportRows)
                .Select(u => new
                {
                    u.FullName,
                    u.Username,
                    u.Email,
                    u.Phone,
                    Role = u.UserRole!.RoleName,
                    u.IsActive,
                    u.CreatedAt
                })
                .ToListAsync();

            return list.Select(u => new string?[]
            {
                u.FullName, u.Username, u.Email, u.Phone, u.Role,
                u.IsActive ? "Active" : "Inactive",
                u.CreatedAt.ToLocalTime().ToString("yyyy-MM-dd")
            }).ToList();
        }

        [HttpGet]
        public async Task<IActionResult> ExportExcel(string? search, int? roleId, string? sort, string? dir)
        {
            var rows = await LoadExportRows(search, roleId, sort, dir);
            var bytes = ExportHelper.ToExcel("Users", ExportHeaders, rows);
            return File(bytes, ExportHelper.ExcelContentType, $"users-{DateTime.Now:yyyyMMdd-HHmm}.xlsx");
        }

        [HttpGet]
        public async Task<IActionResult> ExportPdf(string? search, int? roleId, string? sort, string? dir)
        {
            var rows = await LoadExportRows(search, roleId, sort, dir);
            var bytes = ExportHelper.ToPdf("Users", ExportHeaders, rows);
            return File(bytes, "application/pdf", $"users-{DateTime.Now:yyyyMMdd-HHmm}.pdf");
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

        // ---------- ACTIVATE / DEACTIVATE (called by the grid with fetch) ----------
        [HttpPost, ValidateAntiForgeryToken, HasPermission("Users.Manage")]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var user = await _db.Users.FindAsync(id);
            if (user == null) return Json(new { ok = false, message = "User not found." });

            if (user.Id == CurrentUserId())
                return Json(new { ok = false, message = "You cannot deactivate your own account." });

            user.IsActive = !user.IsActive;
            await _db.SaveChangesAsync();

            return Json(new
            {
                ok = true,
                message = $"User '{user.Username}' is now {(user.IsActive ? "active" : "inactive")}."
            });
        }

        // ---------- helpers ----------
        private IQueryable<User> BuildQuery(string? search, int? roleId)
        {
            var query = _db.Users.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim().ToLower();
                query = query.Where(u => u.FullName.ToLower().Contains(s)
                                      || u.Username.ToLower().Contains(s)
                                      || (u.Email != null && u.Email.ToLower().Contains(s)));
            }

            if (roleId.HasValue && roleId.Value > 0)
                query = query.Where(u => u.UserRoleId == roleId.Value);

            return query;
        }

        // Only these column names are accepted, so nobody can sort by arbitrary fields
        private static IOrderedQueryable<User> ApplySort(IQueryable<User> q, string? sort, string? dir)
        {
            var desc = string.Equals(dir, "desc", StringComparison.OrdinalIgnoreCase);

            IOrderedQueryable<User> ordered = (sort ?? "").ToLower() switch
            {
                "username" => desc ? q.OrderByDescending(u => u.Username) : q.OrderBy(u => u.Username),
                "email" => desc ? q.OrderByDescending(u => u.Email) : q.OrderBy(u => u.Email),
                "role" => desc ? q.OrderByDescending(u => u.UserRole!.RoleName) : q.OrderBy(u => u.UserRole!.RoleName),
                "isactive" => desc ? q.OrderByDescending(u => u.IsActive) : q.OrderBy(u => u.IsActive),
                "createdat" => desc ? q.OrderByDescending(u => u.CreatedAt) : q.OrderBy(u => u.CreatedAt),
                _ => desc ? q.OrderByDescending(u => u.FullName) : q.OrderBy(u => u.FullName)
            };

            return ordered.ThenBy(u => u.Id);
        }

        private Task<List<UserRole>> LoadRoles() =>
            _db.UserRoles.Where(r => r.IsActive).OrderBy(r => r.RoleName).ToListAsync();

        private int CurrentUserId() =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

        private int GetCompanyId() =>
            int.TryParse(User.FindFirstValue("CompanyId"), out var id) ? id : _db.Companies.First().Id;
    }
}