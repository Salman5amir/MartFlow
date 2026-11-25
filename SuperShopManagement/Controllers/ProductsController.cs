using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SuperShopManagement.Data;
using SuperShopManagement.Models;
using SuperShopManagement.Security;

namespace SuperShopManagement.Controllers
{
    [HasPermission("Products.View")]
    public class ProductsController : Controller
    {
        private const int PageSize = 10;
        private readonly AppDbContext _db;

        public ProductsController(AppDbContext db)
        {
            _db = db;
        }

        // ---------- LIST (server-side pagination, search, category filter, low-stock filter) ----------
        public async Task<IActionResult> Index(string? search, int? categoryId, bool lowStock = false, int page = 1)
        {
            var query = _db.Products.Include(p => p.Category).AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim().ToLower();
                query = query.Where(p => p.Name.ToLower().Contains(s)
                                      || (p.Barcode != null && p.Barcode.ToLower().Contains(s)));
            }

            if (categoryId.HasValue && categoryId.Value > 0)
                query = query.Where(p => p.CategoryId == categoryId.Value);

            if (lowStock)
                query = query.Where(p => p.StockQuantity <= p.ReorderLevel);

            var total = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
            page = Math.Clamp(page, 1, totalPages);

            var items = await query
                .OrderBy(p => p.Name).ThenBy(p => p.Id)
                .Skip((page - 1) * PageSize)
                .Take(PageSize)
                .ToListAsync();

            return View(new ProductListViewModel
            {
                Search = search,
                CategoryId = categoryId,
                LowStock = lowStock,
                Categories = await _db.Categories.OrderBy(c => c.Name).ToListAsync(),
                Result = new PagedResult<Product>
                {
                    Items = items,
                    Page = page,
                    PageSize = PageSize,
                    TotalCount = total
                }
            });
        }

        // ---------- CREATE ----------
        [HttpGet, HasPermission("Products.Manage")]
        public async Task<IActionResult> Create()
        {
            return View(new ProductFormViewModel { Categories = await LoadCategories(null) });
        }

        [HttpPost, ValidateAntiForgeryToken, HasPermission("Products.Manage")]
        public async Task<IActionResult> Create(ProductFormViewModel model)
        {
            model.Barcode = string.IsNullOrWhiteSpace(model.Barcode) ? null : model.Barcode.Trim();

            if (model.Barcode != null && await _db.Products.AnyAsync(p => p.Barcode == model.Barcode))
                ModelState.AddModelError(nameof(model.Barcode), "This barcode is already used by another product.");

            if (!await _db.Categories.AnyAsync(c => c.Id == model.CategoryId && c.IsActive))
                ModelState.AddModelError(nameof(model.CategoryId), "Please select a valid category.");

            if (!ModelState.IsValid)
            {
                model.Categories = await LoadCategories(null);
                return View(model);
            }

            var product = new Product
            {
                Name = model.Name.Trim(),
                Barcode = model.Barcode,
                CategoryId = model.CategoryId,
                Unit = model.Unit.Trim(),
                CostPrice = model.CostPrice,
                SellPrice = model.SellPrice,
                StockQuantity = model.StockQuantity,
                ReorderLevel = model.ReorderLevel,
                IsActive = model.IsActive
            };
            _db.Products.Add(product);
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Product '{product.Name}' was created.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- EDIT (stock is NOT edited here; purchases and sales will change it) ----------
        [HttpGet, HasPermission("Products.Manage")]
        public async Task<IActionResult> Edit(int id)
        {
            var p = await _db.Products.FindAsync(id);
            if (p == null) return NotFound();

            return View(new ProductFormViewModel
            {
                Id = p.Id,
                Name = p.Name,
                Barcode = p.Barcode,
                CategoryId = p.CategoryId,
                Unit = p.Unit,
                CostPrice = p.CostPrice,
                SellPrice = p.SellPrice,
                StockQuantity = p.StockQuantity,
                ReorderLevel = p.ReorderLevel,
                IsActive = p.IsActive,
                Categories = await LoadCategories(p.CategoryId)
            });
        }

        [HttpPost, ValidateAntiForgeryToken, HasPermission("Products.Manage")]
        public async Task<IActionResult> Edit(ProductFormViewModel model)
        {
            var p = await _db.Products.FindAsync(model.Id);
            if (p == null) return NotFound();

            model.Barcode = string.IsNullOrWhiteSpace(model.Barcode) ? null : model.Barcode.Trim();

            if (model.Barcode != null && await _db.Products.AnyAsync(x => x.Barcode == model.Barcode && x.Id != model.Id))
                ModelState.AddModelError(nameof(model.Barcode), "This barcode is already used by another product.");

            if (!await _db.Categories.AnyAsync(c => c.Id == model.CategoryId))
                ModelState.AddModelError(nameof(model.CategoryId), "Please select a valid category.");

            if (!ModelState.IsValid)
            {
                model.StockQuantity = p.StockQuantity;
                model.Categories = await LoadCategories(p.CategoryId);
                return View(model);
            }

            p.Name = model.Name.Trim();
            p.Barcode = model.Barcode;
            p.CategoryId = model.CategoryId;
            p.Unit = model.Unit.Trim();
            p.CostPrice = model.CostPrice;
            p.SellPrice = model.SellPrice;
            p.ReorderLevel = model.ReorderLevel;
            p.IsActive = model.IsActive;
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Product '{p.Name}' was updated.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- ACTIVATE / DEACTIVATE ----------
        [HttpPost, ValidateAntiForgeryToken, HasPermission("Products.Manage")]
        public async Task<IActionResult> ToggleActive(int id, string? search, int? categoryId, bool lowStock = false, int page = 1)
        {
            var p = await _db.Products.FindAsync(id);
            if (p == null) return NotFound();

            p.IsActive = !p.IsActive;
            await _db.SaveChangesAsync();
            TempData["Success"] = $"'{p.Name}' is now {(p.IsActive ? "active" : "inactive")}.";

            return RedirectToAction(nameof(Index), new { search, categoryId, lowStock, page });
        }

        // ---------- helper: active categories, plus the product's current one ----------
        private Task<List<Category>> LoadCategories(int? currentId) =>
            _db.Categories
               .Where(c => c.IsActive || (currentId.HasValue && c.Id == currentId.Value))
               .OrderBy(c => c.Name)
               .ToListAsync();
    }
}