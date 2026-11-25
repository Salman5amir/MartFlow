using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SuperShopManagement.Data;
using SuperShopManagement.Models;
using SuperShopManagement.Security;

namespace SuperShopManagement.Controllers
{
    [HasPermission("Products.View")]
    public class CategoriesController : Controller
    {
        private readonly AppDbContext _db;

        public CategoriesController(AppDbContext db)
        {
            _db = db;
        }

        public async Task<IActionResult> Index()
        {
            var list = await _db.Categories
                .Include(c => c.Products)
                .OrderBy(c => c.Name)
                .ToListAsync();
            return View(list);
        }

        [HttpGet, HasPermission("Products.Manage")]
        public IActionResult Create() => View("Form", new CategoryFormViewModel());

        [HttpPost, ValidateAntiForgeryToken, HasPermission("Products.Manage")]
        public async Task<IActionResult> Create(CategoryFormViewModel model)
        {
            var name = model.Name?.Trim() ?? "";
            if (await _db.Categories.AnyAsync(c => c.Name.ToLower() == name.ToLower()))
                ModelState.AddModelError(nameof(model.Name), "A category with this name already exists.");

            if (!ModelState.IsValid) return View("Form", model);

            _db.Categories.Add(new Category { Name = name, Description = model.Description, IsActive = model.IsActive });
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Category '{name}' was created.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet, HasPermission("Products.Manage")]
        public async Task<IActionResult> Edit(int id)
        {
            var c = await _db.Categories.FindAsync(id);
            if (c == null) return NotFound();

            return View("Form", new CategoryFormViewModel
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                IsActive = c.IsActive
            });
        }

        [HttpPost, ValidateAntiForgeryToken, HasPermission("Products.Manage")]
        public async Task<IActionResult> Edit(CategoryFormViewModel model)
        {
            var c = await _db.Categories.FindAsync(model.Id);
            if (c == null) return NotFound();

            var name = model.Name?.Trim() ?? "";
            if (await _db.Categories.AnyAsync(x => x.Name.ToLower() == name.ToLower() && x.Id != model.Id))
                ModelState.AddModelError(nameof(model.Name), "A category with this name already exists.");

            if (!model.IsActive && c.IsActive &&
                await _db.Products.AnyAsync(p => p.CategoryId == c.Id && p.IsActive))
                ModelState.AddModelError("", "This category still has active products. Move or deactivate them first.");

            if (!ModelState.IsValid) return View("Form", model);

            c.Name = name;
            c.Description = model.Description;
            c.IsActive = model.IsActive;
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Category '{c.Name}' was updated.";
            return RedirectToAction(nameof(Index));
        }
    }
}