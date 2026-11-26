using SuperShopManagement.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SuperShopManagement.Data;
using SuperShopManagement.Models;
using SuperShopManagement.Security;

namespace SuperShopManagement.Controllers
{
    [HasPermission("Roles.View")]
    public class RolesController : Controller
    {
        private readonly AppDbContext _db;

        public RolesController(AppDbContext db)
        {
            _db = db;
        }

        // ---------- LIST (grid loads its own data) ----------
        public IActionResult Index() => View();

        [HttpGet]
        public async Task<IActionResult> GetData(string? search, string? sort, string? dir,
                                                 int page = 1, int size = 10)
        {
            size = Math.Clamp(size, 1, 100);
            var query = BuildQuery(search);

            var total = await query.CountAsync();
            var lastPage = Math.Max(1, (int)Math.Ceiling(total / (double)size));
            page = Math.Clamp(page, 1, lastPage);

            var rows = await ApplySort(query, sort, dir)
                .Skip((page - 1) * size)
                .Take(size)
                .Select(r => new
                {
                    id = r.Id,
                    roleName = r.RoleName,
                    description = r.Description,
                    userCount = r.Users.Count,
                    permissionCount = r.RolePermissions.Count,
                    isActive = r.IsActive
                })
                .ToListAsync();

            return Json(new { last_page = lastPage, last_row = total, data = rows });
        }

        private static readonly string[] ExportHeaders = { "Role", "Description", "Users", "Permissions", "Status" };

        private async Task<List<string?[]>> LoadExportRows(string? search, string? sort, string? dir)
        {
            var list = await ApplySort(BuildQuery(search), sort, dir)
                .Take(50000)
                .Select(r => new {
                    r.RoleName,
                    r.Description,
                    Users = r.Users.Count,
                    Perms = r.RolePermissions.Count,
                    r.IsActive
                })
                .ToListAsync();

            return list.Select(r => new string?[]
            {
                r.RoleName, r.Description, r.Users.ToString(), r.Perms.ToString(),
                r.IsActive ? "Active" : "Inactive"
            }).ToList();
        }

        [HttpGet]
        public async Task<IActionResult> ExportExcel(string? search, string? sort, string? dir)
        {
            var rows = await LoadExportRows(search, sort, dir);
            return File(ExportHelper.ToExcel("Roles", ExportHeaders, rows),
                ExportHelper.ExcelContentType, $"roles-{DateTime.Now:yyyyMMdd-HHmm}.xlsx");
        }

        [HttpGet]
        public async Task<IActionResult> ExportPdf(string? search, string? sort, string? dir)
        {
            var rows = await LoadExportRows(search, sort, dir);
            return File(ExportHelper.ToPdf("Roles", ExportHeaders, rows),
                "application/pdf", $"roles-{DateTime.Now:yyyyMMdd-HHmm}.pdf");
        }

        private IQueryable<UserRole> BuildQuery(string? search)
        {
            var q = _db.UserRoles.AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim().ToLower();
                q = q.Where(r => r.RoleName.ToLower().Contains(s) || (r.Description != null && r.Description.ToLower().Contains(s)));
            }
            return q;
        }

        private static IOrderedQueryable<UserRole> ApplySort(IQueryable<UserRole> q, string? sort, string? dir)
        {
            var desc = string.Equals(dir, "desc", StringComparison.OrdinalIgnoreCase);
            IOrderedQueryable<UserRole> o = (sort ?? "").ToLower() switch
            {
                "description" => desc ? q.OrderByDescending(r => r.Description) : q.OrderBy(r => r.Description),
                "usercount" => desc ? q.OrderByDescending(r => r.Users.Count) : q.OrderBy(r => r.Users.Count),
                "permissioncount" => desc ? q.OrderByDescending(r => r.RolePermissions.Count) : q.OrderBy(r => r.RolePermissions.Count),
                "isactive" => desc ? q.OrderByDescending(r => r.IsActive) : q.OrderBy(r => r.IsActive),
                _ => desc ? q.OrderByDescending(r => r.RoleName) : q.OrderBy(r => r.RoleName)
            };
            return o.ThenBy(r => r.Id);
        }

        // ---------- CREATE ----------
        [HttpGet, HasPermission("Roles.Manage")]
        public IActionResult Create()
        {
            return View("Form", new RoleFormViewModel());
        }

        [HttpPost, ValidateAntiForgeryToken, HasPermission("Roles.Manage")]
        public async Task<IActionResult> Create(RoleFormViewModel model)
        {
            var name = model.RoleName?.Trim() ?? "";

            if (await _db.UserRoles.AnyAsync(r => r.RoleName.ToLower() == name.ToLower()))
                ModelState.AddModelError(nameof(model.RoleName), "A role with this name already exists.");

            if (!ModelState.IsValid) return View("Form", model);

            var role = new UserRole
            {
                RoleName = name,
                Description = model.Description,
                IsActive = model.IsActive
            };
            _db.UserRoles.Add(role);
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Role '{role.RoleName}' was created. Now choose its permissions.";
            return RedirectToAction(nameof(Permissions), new { id = role.Id });
        }

        // ---------- EDIT ----------
        [HttpGet, HasPermission("Roles.Manage")]
        public async Task<IActionResult> Edit(int id)
        {
            var role = await _db.UserRoles.FindAsync(id);
            if (role == null) return NotFound();

            return View("Form", new RoleFormViewModel
            {
                Id = role.Id,
                RoleName = role.RoleName,
                Description = role.Description,
                IsActive = role.IsActive
            });
        }

        [HttpPost, ValidateAntiForgeryToken, HasPermission("Roles.Manage")]
        public async Task<IActionResult> Edit(RoleFormViewModel model)
        {
            var role = await _db.UserRoles.FindAsync(model.Id);
            if (role == null) return NotFound();

            var name = model.RoleName?.Trim() ?? "";

            if (await _db.UserRoles.AnyAsync(r => r.RoleName.ToLower() == name.ToLower() && r.Id != model.Id))
                ModelState.AddModelError(nameof(model.RoleName), "A role with this name already exists.");

            // The Admin role is special: the code checks for the name "Admin"
            if (role.RoleName == "Admin" && (name != "Admin" || !model.IsActive))
                ModelState.AddModelError("", "The Admin role cannot be renamed or deactivated.");

            // Do not deactivate a role that still has users (they could not log in)
            if (!model.IsActive && role.IsActive && await _db.Users.AnyAsync(u => u.UserRoleId == role.Id))
                ModelState.AddModelError("", "This role still has users. Move them to another role first.");

            if (!ModelState.IsValid) return View("Form", model);

            role.RoleName = name;
            role.Description = model.Description;
            role.IsActive = model.IsActive;
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Role '{role.RoleName}' was updated.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- PERMISSIONS (checkboxes) ----------
        [HttpGet, HasPermission("Roles.Manage")]
        public async Task<IActionResult> Permissions(int id)
        {
            var role = await _db.UserRoles.FindAsync(id);
            if (role == null) return NotFound();

            var selectedIds = await _db.RolePermissions
                .Where(rp => rp.RoleId == id)
                .Select(rp => rp.PermissionId)
                .ToListAsync();

            var items = await _db.Permissions
                .OrderBy(p => p.GroupName).ThenBy(p => p.Code)
                .Select(p => new PermissionCheck
                {
                    PermissionId = p.Id,
                    Code = p.Code,
                    Name = p.Name,
                    GroupName = p.GroupName,
                    Selected = selectedIds.Contains(p.Id)
                })
                .ToListAsync();

            return View(new RolePermissionsViewModel
            {
                RoleId = role.Id,
                RoleName = role.RoleName,
                Items = items
            });
        }

        [HttpPost, ValidateAntiForgeryToken, HasPermission("Roles.Manage")]
        public async Task<IActionResult> Permissions(RolePermissionsViewModel model)
        {
            var role = await _db.UserRoles.FindAsync(model.RoleId);
            if (role == null) return NotFound();

            var validIds = await _db.Permissions.Select(p => p.Id).ToListAsync();
            var chosen = model.Items
                .Where(i => i.Selected && validIds.Contains(i.PermissionId))
                .Select(i => i.PermissionId)
                .Distinct()
                .ToList();

            // remove old links, add the new ones
            var old = _db.RolePermissions.Where(rp => rp.RoleId == model.RoleId);
            _db.RolePermissions.RemoveRange(old);

            foreach (var pid in chosen)
                _db.RolePermissions.Add(new RolePermission { RoleId = model.RoleId, PermissionId = pid });

            await _db.SaveChangesAsync();

            TempData["Success"] = $"Permissions for '{role.RoleName}' were saved. Users with this role must log out and in again.";
            return RedirectToAction(nameof(Index));
        }
    }
}