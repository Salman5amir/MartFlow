using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SuperShopManagement.Data;
using SuperShopManagement.Helpers;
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
                .Select(c => new
                {
                    id = c.Id,
                    name = c.Name,
                    icon = c.Icon,
                    description = c.Description,
                    productCount = c.Products.Count,
                    isActive = c.IsActive
                })
                .ToListAsync();

            return Json(new { last_page = lastPage, last_row = total, data = rows });
        }

        private static readonly string[] ExportHeaders = { "Category", "Description", "Products", "Status" };

        private async Task<List<string?[]>> LoadExportRows(string? search, string? sort, string? dir)
        {
            var list = await ApplySort(BuildQuery(search), sort, dir)
                .Take(50000)
                .Select(c => new { c.Name, c.Description, Count = c.Products.Count, c.IsActive })
                .ToListAsync();

            return list.Select(c => new string?[]
            {
                c.Name, c.Description, c.Count.ToString(), c.IsActive ? "Active" : "Inactive"
            }).ToList();
        }

        [HttpGet]
        public async Task<IActionResult> ExportExcel(string? search, string? sort, string? dir)
        {
            var rows = await LoadExportRows(search, sort, dir);
            return File(ExportHelper.ToExcel("Categories", ExportHeaders, rows),
                ExportHelper.ExcelContentType, $"categories-{DateTime.Now:yyyyMMdd-HHmm}.xlsx");
        }

        [HttpGet]
        public async Task<IActionResult> ExportPdf(string? search, string? sort, string? dir)
        {
            var rows = await LoadExportRows(search, sort, dir);
            return File(ExportHelper.ToPdf("Categories", ExportHeaders, rows),
                "application/pdf", $"categories-{DateTime.Now:yyyyMMdd-HHmm}.pdf");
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

            _db.Categories.Add(new Category { Name = name, Description = model.Description, Icon = model.Icon, IsActive = model.IsActive });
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
                Icon = c.Icon,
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
            c.Icon = model.Icon;
            c.IsActive = model.IsActive;
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Category '{c.Name}' was updated.";
            return RedirectToAction(nameof(Index));
        }

        private IQueryable<Category> BuildQuery(string? search)
        {
            var q = _db.Categories.AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim().ToLower();
                q = q.Where(c => c.Name.ToLower().Contains(s) || (c.Description != null && c.Description.ToLower().Contains(s)));
            }
            return q;
        }

        private static IOrderedQueryable<Category> ApplySort(IQueryable<Category> q, string? sort, string? dir)
        {
            var desc = string.Equals(dir, "desc", StringComparison.OrdinalIgnoreCase);
            IOrderedQueryable<Category> o = (sort ?? "").ToLower() switch
            {
                "description" => desc ? q.OrderByDescending(c => c.Description) : q.OrderBy(c => c.Description),
                "productcount" => desc ? q.OrderByDescending(c => c.Products.Count) : q.OrderBy(c => c.Products.Count),
                "isactive" => desc ? q.OrderByDescending(c => c.IsActive) : q.OrderBy(c => c.IsActive),
                _ => desc ? q.OrderByDescending(c => c.Name) : q.OrderBy(c => c.Name)
            };
            return o.ThenBy(c => c.Id);
        }
    }
}