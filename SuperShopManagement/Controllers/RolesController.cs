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

        // ---------- LIST ----------
        public async Task<IActionResult> Index()
        {
            var roles = await _db.UserRoles
                .OrderBy(r => r.RoleName)
                .Select(r => new RoleListItem
                {
                    Id = r.Id,
                    RoleName = r.RoleName,
                    Description = r.Description,
                    IsActive = r.IsActive,
                    UserCount = r.Users.Count,
                    PermissionCount = r.RolePermissions.Count
                })
                .ToListAsync();

            return View(roles);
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