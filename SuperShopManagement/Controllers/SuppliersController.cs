using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SuperShopManagement.Data;
using SuperShopManagement.Helpers;
using SuperShopManagement.Models;
using SuperShopManagement.Security;

namespace SuperShopManagement.Controllers
{
    [HasPermission("Stock.View")]
    public class SuppliersController : Controller
    {
        private readonly AppDbContext _db;

        public SuppliersController(AppDbContext db)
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
                .Select(s => new
                {
                    id = s.Id,
                    name = s.Name,
                    contactPerson = s.ContactPerson,
                    phone = s.Phone,
                    email = s.Email,
                    purchaseCount = s.Purchases.Count,
                    isActive = s.IsActive
                })
                .ToListAsync();

            return Json(new { last_page = lastPage, last_row = total, data = rows });
        }

        private static readonly string[] ExportHeaders =
            { "Supplier", "Contact", "Phone", "Email", "Purchases", "Status" };

        private async Task<List<string?[]>> LoadExportRows(string? search, string? sort, string? dir)
        {
            var list = await ApplySort(BuildQuery(search), sort, dir)
                .Take(50000)
                .Select(s => new { s.Name, s.ContactPerson, s.Phone, s.Email, Count = s.Purchases.Count, s.IsActive })
                .ToListAsync();

            return list.Select(s => new string?[]
            {
                s.Name, s.ContactPerson, s.Phone, s.Email, s.Count.ToString(), s.IsActive ? "Active" : "Inactive"
            }).ToList();
        }

        [HttpGet]
        public async Task<IActionResult> ExportExcel(string? search, string? sort, string? dir)
        {
            var rows = await LoadExportRows(search, sort, dir);
            return File(ExportHelper.ToExcel("Suppliers", ExportHeaders, rows),
                ExportHelper.ExcelContentType, $"suppliers-{DateTime.Now:yyyyMMdd-HHmm}.xlsx");
        }

        [HttpGet]
        public async Task<IActionResult> ExportPdf(string? search, string? sort, string? dir)
        {
            var rows = await LoadExportRows(search, sort, dir);
            return File(ExportHelper.ToPdf("Suppliers", ExportHeaders, rows),
                "application/pdf", $"suppliers-{DateTime.Now:yyyyMMdd-HHmm}.pdf");
        }

        [HttpGet, HasPermission("Stock.Manage")]
        public IActionResult Create() => View("Form", new SupplierFormViewModel());

        [HttpPost, ValidateAntiForgeryToken, HasPermission("Stock.Manage")]
        public async Task<IActionResult> Create(SupplierFormViewModel model)
        {
            var name = model.Name?.Trim() ?? "";
            if (await _db.Suppliers.AnyAsync(s => s.Name.ToLower() == name.ToLower()))
                ModelState.AddModelError(nameof(model.Name), "A supplier with this name already exists.");

            if (!ModelState.IsValid) return View("Form", model);

            _db.Suppliers.Add(new Supplier
            {
                Name = name,
                ContactPerson = model.ContactPerson,
                Phone = model.Phone,
                Email = model.Email,
                Address = model.Address,
                IsActive = model.IsActive
            });
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Supplier '{name}' was created.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet, HasPermission("Stock.Manage")]
        public async Task<IActionResult> Edit(int id)
        {
            var s = await _db.Suppliers.FindAsync(id);
            if (s == null) return NotFound();

            return View("Form", new SupplierFormViewModel
            {
                Id = s.Id,
                Name = s.Name,
                ContactPerson = s.ContactPerson,
                Phone = s.Phone,
                Email = s.Email,
                Address = s.Address,
                IsActive = s.IsActive
            });
        }

        [HttpPost, ValidateAntiForgeryToken, HasPermission("Stock.Manage")]
        public async Task<IActionResult> Edit(SupplierFormViewModel model)
        {
            var s = await _db.Suppliers.FindAsync(model.Id);
            if (s == null) return NotFound();

            var name = model.Name?.Trim() ?? "";
            if (await _db.Suppliers.AnyAsync(x => x.Name.ToLower() == name.ToLower() && x.Id != model.Id))
                ModelState.AddModelError(nameof(model.Name), "A supplier with this name already exists.");

            if (!ModelState.IsValid) return View("Form", model);

            s.Name = name;
            s.ContactPerson = model.ContactPerson;
            s.Phone = model.Phone;
            s.Email = model.Email;
            s.Address = model.Address;
            s.IsActive = model.IsActive;
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Supplier '{s.Name}' was updated.";
            return RedirectToAction(nameof(Index));
        }

        private IQueryable<Supplier> BuildQuery(string? search)
        {
            var q = _db.Suppliers.AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var t = search.Trim().ToLower();
                q = q.Where(s => s.Name.ToLower().Contains(t)
                              || (s.ContactPerson != null && s.ContactPerson.ToLower().Contains(t))
                              || (s.Phone != null && s.Phone.Contains(t)));
            }
            return q;
        }

        private static IOrderedQueryable<Supplier> ApplySort(IQueryable<Supplier> q, string? sort, string? dir)
        {
            var desc = string.Equals(dir, "desc", StringComparison.OrdinalIgnoreCase);
            IOrderedQueryable<Supplier> o = (sort ?? "").ToLower() switch
            {
                "contactperson" => desc ? q.OrderByDescending(s => s.ContactPerson) : q.OrderBy(s => s.ContactPerson),
                "phone" => desc ? q.OrderByDescending(s => s.Phone) : q.OrderBy(s => s.Phone),
                "purchasecount" => desc ? q.OrderByDescending(s => s.Purchases.Count) : q.OrderBy(s => s.Purchases.Count),
                "isactive" => desc ? q.OrderByDescending(s => s.IsActive) : q.OrderBy(s => s.IsActive),
                _ => desc ? q.OrderByDescending(s => s.Name) : q.OrderBy(s => s.Name)
            };
            return o.ThenBy(s => s.Id);
        }
    }
}