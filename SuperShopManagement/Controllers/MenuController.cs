using SuperShopManagement.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SuperShopManagement.Data;
using SuperShopManagement.Models;
using SuperShopManagement.Security;

namespace SuperShopManagement.Controllers
{
    [HasPermission("Menu.View")]
    public class MenuController : Controller
    {
        private readonly AppDbContext _db;

        public MenuController(AppDbContext db)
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
                .Select(m => new
                {
                    id = m.Id,
                    sortOrder = m.SortOrder,
                    group = m.GroupName,
                    title = m.Title,
                    icon = m.Icon,
                    path = "/" + m.Controller + "/" + m.Action,
                    permissionCode = m.PermissionCode,
                    isActive = m.IsActive,
                    isProtected = m.Controller == "Menu"
                })
                .ToListAsync();

            return Json(new { last_page = lastPage, last_row = total, data = rows });
        }

        private static readonly string[] ExportHeaders = { "Order", "Title", "Page", "Permission", "Status" };

        private async Task<List<string?[]>> LoadExportRows(string? search, string? sort, string? dir)
        {
            var list = await ApplySort(BuildQuery(search), sort, dir).Take(50000).ToListAsync();
            return list.Select(m => new string?[]
            {
                m.SortOrder.ToString(), m.Title, "/" + m.Controller + "/" + m.Action,
                m.PermissionCode ?? "Any logged-in user", m.IsActive ? "Visible" : "Hidden"
            }).ToList();
        }

        [HttpGet]
        public async Task<IActionResult> ExportExcel(string? search, string? sort, string? dir)
        {
            var rows = await LoadExportRows(search, sort, dir);
            return File(ExportHelper.ToExcel("Menu", ExportHeaders, rows),
                ExportHelper.ExcelContentType, $"menu-{DateTime.Now:yyyyMMdd-HHmm}.xlsx");
        }

        [HttpGet]
        public async Task<IActionResult> ExportPdf(string? search, string? sort, string? dir)
        {
            var rows = await LoadExportRows(search, sort, dir);
            return File(ExportHelper.ToPdf("Menu items", ExportHeaders, rows),
                "application/pdf", $"menu-{DateTime.Now:yyyyMMdd-HHmm}.pdf");
        }

        private IQueryable<MenuItem> BuildQuery(string? search)
        {
            var q = _db.MenuItems.AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim().ToLower();
                q = q.Where(m => m.Title.ToLower().Contains(s) || m.Controller.ToLower().Contains(s)
                              || (m.PermissionCode != null && m.PermissionCode.ToLower().Contains(s)));
            }
            return q;
        }

        private static IOrderedQueryable<MenuItem> ApplySort(IQueryable<MenuItem> q, string? sort, string? dir)
        {
            var desc = string.Equals(dir, "desc", StringComparison.OrdinalIgnoreCase);
            IOrderedQueryable<MenuItem> o = (sort ?? "").ToLower() switch
            {
                "title" => desc ? q.OrderByDescending(m => m.Title) : q.OrderBy(m => m.Title),
                "path" => desc ? q.OrderByDescending(m => m.Controller) : q.OrderBy(m => m.Controller),
                "permissioncode" => desc ? q.OrderByDescending(m => m.PermissionCode) : q.OrderBy(m => m.PermissionCode),
                "isactive" => desc ? q.OrderByDescending(m => m.IsActive) : q.OrderBy(m => m.IsActive),
                _ => desc ? q.OrderByDescending(m => m.SortOrder) : q.OrderBy(m => m.SortOrder)
            };
            return o.ThenBy(m => m.Id);
        }

        // ---------- CREATE ----------
        [HttpGet, HasPermission("Menu.Manage")]
        public async Task<IActionResult> Create()
        {
            return View("Form", await Fill(new MenuFormViewModel()));
        }

        [HttpPost, ValidateAntiForgeryToken, HasPermission("Menu.Manage")]
        public async Task<IActionResult> Create(MenuFormViewModel model)
        {
            await Validate(model);
            if (!ModelState.IsValid) return View("Form", await Fill(model));

            _db.MenuItems.Add(new MenuItem
            {
                Title = model.Title.Trim(),
                Icon = model.Icon,
                Controller = model.Controller,
                Action = model.Action,
                PermissionCode = string.IsNullOrWhiteSpace(model.PermissionCode) ? null : model.PermissionCode,
                SortOrder = model.SortOrder,
                GroupName = model.GroupName.Trim(),
                Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
                IsActive = model.IsActive
            });
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Menu item '{model.Title}' was added.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- EDIT ----------
        [HttpGet, HasPermission("Menu.Manage")]
        public async Task<IActionResult> Edit(int id)
        {
            var m = await _db.MenuItems.FindAsync(id);
            if (m == null) return NotFound();

            return View("Form", await Fill(new MenuFormViewModel
            {
                Id = m.Id,
                Title = m.Title,
                Icon = m.Icon,
                Controller = m.Controller,
                Action = m.Action,
                PermissionCode = m.PermissionCode,
                SortOrder = m.SortOrder,
                GroupName = m.GroupName,
                Description = m.Description,
                IsActive = m.IsActive
            }));
        }

        [HttpPost, ValidateAntiForgeryToken, HasPermission("Menu.Manage")]
        public async Task<IActionResult> Edit(MenuFormViewModel model)
        {
            var m = await _db.MenuItems.FindAsync(model.Id);
            if (m == null) return NotFound();

            await Validate(model);

            // The Menu Manager link itself must stay, or you could lock yourself out of this screen
            if (m.Controller == "Menu" &&
                (!model.IsActive || !string.Equals(model.Controller, "Menu", StringComparison.OrdinalIgnoreCase)))
                ModelState.AddModelError("", "The Menu Manager link cannot be hidden or redirected.");

            if (!ModelState.IsValid) return View("Form", await Fill(model));

            m.Title = model.Title.Trim();
            m.Icon = model.Icon;
            m.Controller = model.Controller;
            m.Action = model.Action;
            m.PermissionCode = string.IsNullOrWhiteSpace(model.PermissionCode) ? null : model.PermissionCode;
            m.SortOrder = model.SortOrder;
            m.GroupName = model.GroupName.Trim();
            m.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
            m.IsActive = model.IsActive;
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Menu item '{m.Title}' was updated.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- SHOW / HIDE (grid calls this with fetch) ----------
        [HttpPost, ValidateAntiForgeryToken, HasPermission("Menu.Manage")]
        public async Task<IActionResult> Toggle(int id)
        {
            var m = await _db.MenuItems.FindAsync(id);
            if (m == null) return Json(new { ok = false, message = "Menu item not found." });

            if (m.Controller == "Menu")
                return Json(new { ok = false, message = "The Menu Manager link cannot be hidden." });

            m.IsActive = !m.IsActive;
            await _db.SaveChangesAsync();
            return Json(new { ok = true, message = $"'{m.Title}' is now {(m.IsActive ? "visible" : "hidden")}." });
        }

        // ---------- DELETE ----------
        [HttpPost, ValidateAntiForgeryToken, HasPermission("Menu.Manage")]
        public async Task<IActionResult> Delete(int id)
        {
            var m = await _db.MenuItems.FindAsync(id);
            if (m == null) return Json(new { ok = false, message = "Menu item not found." });

            if (m.Controller == "Menu")
                return Json(new { ok = false, message = "The Menu Manager link cannot be deleted." });

            _db.MenuItems.Remove(m);
            await _db.SaveChangesAsync();
            return Json(new { ok = true, message = $"'{m.Title}' was deleted." });
        }

        // ---------- helpers ----------
        private async Task<MenuFormViewModel> Fill(MenuFormViewModel model)
        {
            model.Permissions = await _db.Permissions.OrderBy(p => p.GroupName).ThenBy(p => p.Code).ToListAsync();
            model.ControllerNames = GetControllerNames();
            return model;
        }

        private async Task Validate(MenuFormViewModel model)
        {
            // the controller must really exist in this project
            var match = GetControllerNames()
                .FirstOrDefault(c => string.Equals(c, model.Controller, StringComparison.OrdinalIgnoreCase));
            if (match == null)
                ModelState.AddModelError(nameof(model.Controller), "No controller with this name exists in the project.");
            else
                model.Controller = match; // use the exact spelling

            // the permission code must exist (or be empty = any logged-in user)
            if (!string.IsNullOrWhiteSpace(model.PermissionCode) &&
                !await _db.Permissions.AnyAsync(p => p.Code == model.PermissionCode))
                ModelState.AddModelError(nameof(model.PermissionCode), "Unknown permission.");
        }

        private static List<string> GetControllerNames() =>
            typeof(MenuController).Assembly.GetTypes()
                .Where(t => typeof(Controller).IsAssignableFrom(t) && !t.IsAbstract && t.Name.EndsWith("Controller"))
                .Select(t => t.Name[..^"Controller".Length])
                .OrderBy(n => n)
                .ToList();
    }
}