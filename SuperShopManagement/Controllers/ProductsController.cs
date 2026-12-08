using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SuperShopManagement.Data;
using SuperShopManagement.Helpers;
using SuperShopManagement.Models;
using SuperShopManagement.Security;

namespace SuperShopManagement.Controllers
{
    [HasPermission("Products.View")]
    public class ProductsController : Controller
    {
        private const int MaxExportRows = 50000;
        private readonly AppDbContext _db;
        private readonly IWebHostEnvironment _env;

        private readonly ImageService _images;

        public ProductsController(AppDbContext db, IWebHostEnvironment env, ImageService images)
        {
            _db = db;
            _env = env;
            _images = images;
        }

        // ---------- PAGE ----------
        public async Task<IActionResult> Index()
        {
            return View(new ProductListViewModel
            {
                Categories = await _db.Categories.OrderBy(c => c.Name).ToListAsync()
            });
        }

        // ---------- GRID DATA ----------
        [HttpGet]
        public async Task<IActionResult> GetData(string? search, int? categoryId, bool lowStock = false,
                                                 string? sort = null, string? dir = null,
                                                 int page = 1, int size = 10)
        {
            size = Math.Clamp(size, 1, 100);
            var query = BuildQuery(search, categoryId, lowStock);

            var total = await query.CountAsync();
            var lastPage = Math.Max(1, (int)Math.Ceiling(total / (double)size));
            page = Math.Clamp(page, 1, lastPage);

            var rows = await ApplySort(query, sort, dir)
                .Skip((page - 1) * size)
                .Take(size)
                .Select(p => new
                {
                    id = p.Id,
                    imageUrl = p.ImageUrl,
                    name = p.Name,
                    barcode = p.Barcode,
                    category = p.Category!.Name,
                    costPrice = p.CostPrice,
                    sellPrice = p.SellPrice,
                    stockQuantity = p.StockQuantity,
                    unit = p.Unit,
                    reorderLevel = p.ReorderLevel,
                    isLow = p.StockQuantity <= p.ReorderLevel,
                    isActive = p.IsActive
                })
                .ToListAsync();

            return Json(new { last_page = lastPage, last_row = total, data = rows });
        }

        // ---------- EXPORT ----------
        private static readonly string[] ExportHeaders =
            { "Product", "Barcode", "Category", "Cost (Tk)", "Price (Tk)", "Stock", "Unit", "Status" };

        private async Task<List<string?[]>> LoadExportRows(string? search, int? categoryId, bool lowStock,
                                                           string? sort, string? dir)
        {
            var list = await ApplySort(BuildQuery(search, categoryId, lowStock), sort, dir)
                .Take(MaxExportRows)
                .Select(p => new
                {
                    p.Name,
                    p.Barcode,
                    Category = p.Category!.Name,
                    p.CostPrice,
                    p.SellPrice,
                    p.StockQuantity,
                    p.Unit,
                    p.IsActive
                })
                .ToListAsync();

            return list.Select(p => new string?[]
            {
                p.Name, p.Barcode, p.Category,
                p.CostPrice.ToString("N2"), p.SellPrice.ToString("N2"),
                p.StockQuantity.ToString(), p.Unit,
                p.IsActive ? "Active" : "Inactive"
            }).ToList();
        }

        [HttpGet]
        public async Task<IActionResult> ExportExcel(string? search, int? categoryId, bool lowStock = false,
                                                     string? sort = null, string? dir = null)
        {
            var rows = await LoadExportRows(search, categoryId, lowStock, sort, dir);
            var bytes = ExportHelper.ToExcel("Products", ExportHeaders, rows);
            return File(bytes, ExportHelper.ExcelContentType, $"products-{DateTime.Now:yyyyMMdd-HHmm}.xlsx");
        }

        [HttpGet]
        public async Task<IActionResult> ExportPdf(string? search, int? categoryId, bool lowStock = false,
                                                   string? sort = null, string? dir = null)
        {
            var rows = await LoadExportRows(search, categoryId, lowStock, sort, dir);
            var bytes = ExportHelper.ToPdf("Products", ExportHeaders, rows);
            return File(bytes, "application/pdf", $"products-{DateTime.Now:yyyyMMdd-HHmm}.pdf");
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

            // Save the image only after everything else is valid
            string? imageUrl = null;
            if (model.ImageFile is { Length: > 0 })
            {
                var (url, error) = await _images.SaveAsync(model.ImageFile, "products");
                if (error != null)
                {
                    ModelState.AddModelError(nameof(model.ImageFile), error);
                    model.Categories = await LoadCategories(null);
                    return View(model);
                }
                imageUrl = url;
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
                IsActive = model.IsActive,
                ImageUrl = imageUrl
            };
            _db.Products.Add(product);
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Product '{product.Name}' was created.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- EDIT ----------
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
                ImageUrl = p.ImageUrl,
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
                model.ImageUrl = p.ImageUrl;
                model.Categories = await LoadCategories(p.CategoryId);
                return View(model);
            }

            if (model.ImageFile is { Length: > 0 })
            {
                var (url, error) = await _images.SaveAsync(model.ImageFile, "products");
                if (error != null)
                {
                    ModelState.AddModelError(nameof(model.ImageFile), error);
                    model.StockQuantity = p.StockQuantity;
                    model.ImageUrl = p.ImageUrl;
                    model.Categories = await LoadCategories(p.CategoryId);
                    return View(model);
                }

                await _images.DeleteAsync(p.ImageUrl, "products");   // remove the old file
                p.ImageUrl = url;
            }
            else if (model.RemoveImage)
            {
                await _images.DeleteAsync(p.ImageUrl, "products");
                p.ImageUrl = null;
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
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var p = await _db.Products.FindAsync(id);
            if (p == null) return Json(new { ok = false, message = "Product not found." });

            p.IsActive = !p.IsActive;
            await _db.SaveChangesAsync();
            return Json(new { ok = true, message = $"'{p.Name}' is now {(p.IsActive ? "active" : "inactive")}." });
        }

        // ---------- helpers ----------
        private IQueryable<Product> BuildQuery(string? search, int? categoryId, bool lowStock)
        {
            var query = _db.Products.AsQueryable();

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

            return query;
        }

        private static IOrderedQueryable<Product> ApplySort(IQueryable<Product> q, string? sort, string? dir)
        {
            var desc = string.Equals(dir, "desc", StringComparison.OrdinalIgnoreCase);

            IOrderedQueryable<Product> ordered = (sort ?? "").ToLower() switch
            {
                "barcode" => desc ? q.OrderByDescending(p => p.Barcode) : q.OrderBy(p => p.Barcode),
                "category" => desc ? q.OrderByDescending(p => p.Category!.Name) : q.OrderBy(p => p.Category!.Name),
                "costprice" => desc ? q.OrderByDescending(p => p.CostPrice) : q.OrderBy(p => p.CostPrice),
                "sellprice" => desc ? q.OrderByDescending(p => p.SellPrice) : q.OrderBy(p => p.SellPrice),
                "stockquantity" => desc ? q.OrderByDescending(p => p.StockQuantity) : q.OrderBy(p => p.StockQuantity),
                "isactive" => desc ? q.OrderByDescending(p => p.IsActive) : q.OrderBy(p => p.IsActive),
                _ => desc ? q.OrderByDescending(p => p.Name) : q.OrderBy(p => p.Name)
            };
            return ordered.ThenBy(p => p.Id);
        }

        private Task<List<Category>> LoadCategories(int? currentId) =>
            _db.Categories
               .Where(c => c.IsActive || (currentId.HasValue && c.Id == currentId.Value))
               .OrderBy(c => c.Name)
               .ToListAsync();
    }
}