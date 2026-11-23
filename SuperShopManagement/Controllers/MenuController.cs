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

        // ---------- LIST ----------
        public async Task<IActionResult> Index()
        {
            var items = await _db.MenuItems
                .OrderBy(m => m.SortOrder).ThenBy(m => m.Title)
                .ToListAsync();
            return View(items);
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
            m.IsActive = model.IsActive;
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Menu item '{m.Title}' was updated.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- SHOW / HIDE ----------
        [HttpPost, ValidateAntiForgeryToken, HasPermission("Menu.Manage")]
        public async Task<IActionResult> Toggle(int id)
        {
            var m = await _db.MenuItems.FindAsync(id);
            if (m == null) return NotFound();

            if (m.Controller == "Menu")
            {
                TempData["Error"] = "The Menu Manager link cannot be hidden.";
            }
            else
            {
                m.IsActive = !m.IsActive;
                await _db.SaveChangesAsync();
                TempData["Success"] = $"'{m.Title}' is now {(m.IsActive ? "visible" : "hidden")}.";
            }
            return RedirectToAction(nameof(Index));
        }

        // ---------- DELETE ----------
        [HttpPost, ValidateAntiForgeryToken, HasPermission("Menu.Manage")]
        public async Task<IActionResult> Delete(int id)
        {
            var m = await _db.MenuItems.FindAsync(id);
            if (m == null) return NotFound();

            if (m.Controller == "Menu")
            {
                TempData["Error"] = "The Menu Manager link cannot be deleted.";
            }
            else
            {
                _db.MenuItems.Remove(m);
                await _db.SaveChangesAsync();
                TempData["Success"] = $"'{m.Title}' was deleted.";
            }
            return RedirectToAction(nameof(Index));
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