using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SuperShopManagement.Data;
using SuperShopManagement.Helpers;
using SuperShopManagement.Models;
using SuperShopManagement.Security;

namespace SuperShopManagement.Controllers
{
    [HasPermission("Stock.View")]
    public class PurchasesController : Controller
    {
        private const int MaxExportRows = 50000;
        private readonly AppDbContext _db;

        public PurchasesController(AppDbContext db)
        {
            _db = db;
        }

        private int CurrentUserId() =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

        // ---------- LIST PAGE ----------
        public async Task<IActionResult> Index()
        {
            ViewBag.Suppliers = await _db.Suppliers.OrderBy(s => s.Name).ToListAsync();
            return View();
        }

        // ---------- GRID DATA ----------
        [HttpGet]
        public async Task<IActionResult> GetData(string? search, int? supplierId, DateTime? dateFrom, DateTime? dateTo,
                                                 string? sort = null, string? dir = null,
                                                 int page = 1, int size = 10)
        {
            size = Math.Clamp(size, 1, 100);
            var query = BuildQuery(search, supplierId, dateFrom, dateTo);

            var total = await query.CountAsync();
            var lastPage = Math.Max(1, (int)Math.Ceiling(total / (double)size));
            page = Math.Clamp(page, 1, lastPage);

            var rows = await ApplySort(query, sort, dir)
                .Skip((page - 1) * size)
                .Take(size)
                .Select(p => new
                {
                    p.Id,
                    p.ReferenceNo,
                    p.PurchaseDate,
                    Supplier = p.Supplier!.Name,
                    p.SupplierInvoiceNo,
                    ItemCount = p.Items.Count,
                    p.TotalCost,
                    ReceivedBy = p.ReceivedBy != null ? p.ReceivedBy.FullName : null
                })
                .ToListAsync();

            var data = rows.Select(p => new
            {
                id = p.Id,
                referenceNo = p.ReferenceNo,
                purchaseDate = p.PurchaseDate.ToLocalTime().ToString("yyyy-MM-dd HH:mm"),
                supplier = p.Supplier,
                supplierInvoiceNo = p.SupplierInvoiceNo,
                itemCount = p.ItemCount,
                totalCost = p.TotalCost,
                receivedBy = p.ReceivedBy
            });

            return Json(new { last_page = lastPage, last_row = total, data });
        }

        // ---------- EXPORT ----------
        private static readonly string[] ExportHeaders =
            { "Reference", "Date", "Supplier", "Supplier invoice", "Items", "Total cost (Tk)", "Received by" };

        private async Task<List<string?[]>> LoadExportRows(string? search, int? supplierId,
                                                           DateTime? dateFrom, DateTime? dateTo,
                                                           string? sort, string? dir)
        {
            var list = await ApplySort(BuildQuery(search, supplierId, dateFrom, dateTo), sort, dir)
                .Take(MaxExportRows)
                .Select(p => new
                {
                    p.ReferenceNo,
                    p.PurchaseDate,
                    Supplier = p.Supplier!.Name,
                    p.SupplierInvoiceNo,
                    ItemCount = p.Items.Count,
                    p.TotalCost,
                    ReceivedBy = p.ReceivedBy != null ? p.ReceivedBy.FullName : null
                })
                .ToListAsync();

            return list.Select(p => new string?[]
            {
                p.ReferenceNo, p.PurchaseDate.ToLocalTime().ToString("yyyy-MM-dd HH:mm"), p.Supplier,
                p.SupplierInvoiceNo, p.ItemCount.ToString(), p.TotalCost.ToString("N2"), p.ReceivedBy
            }).ToList();
        }

        [HttpGet]
        public async Task<IActionResult> ExportExcel(string? search, int? supplierId, DateTime? dateFrom,
                                                     DateTime? dateTo, string? sort = null, string? dir = null)
        {
            var rows = await LoadExportRows(search, supplierId, dateFrom, dateTo, sort, dir);
            return File(ExportHelper.ToExcel("Purchases", ExportHeaders, rows),
                ExportHelper.ExcelContentType, $"purchases-{DateTime.Now:yyyyMMdd-HHmm}.xlsx");
        }

        [HttpGet]
        public async Task<IActionResult> ExportPdf(string? search, int? supplierId, DateTime? dateFrom,
                                                   DateTime? dateTo, string? sort = null, string? dir = null)
        {
            var rows = await LoadExportRows(search, supplierId, dateFrom, dateTo, sort, dir);
            return File(ExportHelper.ToPdf("Purchases", ExportHeaders, rows),
                "application/pdf", $"purchases-{DateTime.Now:yyyyMMdd-HHmm}.pdf");
        }

        // ---------- RECEIPT ----------
        public async Task<IActionResult> Details(int id)
        {
            var p = await _db.Purchases
                .Include(x => x.Items)
                .Include(x => x.Supplier)
                .Include(x => x.ReceivedBy)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (p == null) return NotFound();
            ViewBag.Company = await _db.Companies.FirstOrDefaultAsync();
            return View(p);
        }

        // ---------- RECEIVE STOCK SCREEN ----------
        [HttpGet, HasPermission("Stock.Receive")]
        public async Task<IActionResult> Create()
        {
            var suppliers = await _db.Suppliers.Where(s => s.IsActive).OrderBy(s => s.Name).ToListAsync();
            return View(suppliers);
        }

        [HttpGet, HasPermission("Stock.Receive")]
        public async Task<IActionResult> SearchProducts(string? term)
        {
            var q = _db.Products.Where(p => p.IsActive);

            if (!string.IsNullOrWhiteSpace(term))
            {
                var s = term.Trim().ToLower();
                q = q.Where(p => p.Name.ToLower().Contains(s)
                              || (p.Barcode != null && p.Barcode.ToLower().Contains(s)));
            }

            var list = await q.OrderBy(p => p.Name).Take(20)
                .Select(p => new
                {
                    id = p.Id,
                    name = p.Name,
                    barcode = p.Barcode,
                    cost = p.CostPrice,
                    stock = p.StockQuantity,
                    unit = p.Unit
                })
                .ToListAsync();

            return Json(list);
        }

        [HttpPost, ValidateAntiForgeryToken, HasPermission("Stock.Receive")]
        public async Task<IActionResult> Create([FromBody] PurchaseRequest req)
        {
            if (req == null || req.Items == null || req.Items.Count == 0)
                return Fail("Add at least one product.");

            var supplier = await _db.Suppliers.FirstOrDefaultAsync(s => s.Id == req.SupplierId && s.IsActive);
            if (supplier == null) return Fail("Please choose an active supplier.");

            var supInvoice = req.SupplierInvoiceNo?.Trim();
            var notes = req.Notes?.Trim();
            if (supInvoice?.Length > 50) return Fail("The supplier invoice number is too long.");
            if (notes?.Length > 300) return Fail("Notes are too long.");

            // Merge duplicate lines of the same product (quantity adds up, cost must match)
            var lines = req.Items
                .GroupBy(i => i.ProductId)
                .Select(g => new
                {
                    ProductId = g.Key,
                    Qty = g.Sum(x => x.Quantity),
                    UnitCost = Math.Round(g.First().UnitCost, 2)
                })
                .ToList();

            if (lines.Any(l => l.Qty < 1 || l.Qty > 100000))
                return Fail("Quantities must be between 1 and 100000.");
            if (lines.Any(l => l.UnitCost < 0 || l.UnitCost > 9999999))
                return Fail("A cost price is not valid.");

            var ids = lines.Select(l => l.ProductId).ToList();
            var products = await _db.Products.AsNoTracking()
                .Where(p => ids.Contains(p.Id) && p.IsActive)
                .ToDictionaryAsync(p => p.Id);

            if (products.Count != lines.Count)
                return Fail("One or more products are no longer available.");

            await using var tx = await _db.Database.BeginTransactionAsync();

            // 1) Increase stock and set the latest cost price (one atomic update per product)
            foreach (var line in lines)
            {
                var pid = line.ProductId;
                var qty = line.Qty;
                var cost = line.UnitCost;

                await _db.Products
                    .Where(p => p.Id == pid)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(p => p.StockQuantity, p => p.StockQuantity + qty)
                        .SetProperty(p => p.CostPrice, cost));
            }

            // 2) Save the purchase and its lines
            var purchase = new Purchase
            {
                ReferenceNo = "TMP-" + Guid.NewGuid().ToString("N")[..20],
                SupplierId = supplier.Id,
                SupplierInvoiceNo = string.IsNullOrWhiteSpace(supInvoice) ? null : supInvoice,
                Notes = string.IsNullOrWhiteSpace(notes) ? null : notes,
                ReceivedById = CurrentUserId()
            };

            foreach (var line in lines)
            {
                var p = products[line.ProductId];
                purchase.Items.Add(new PurchaseItem
                {
                    ProductId = p.Id,
                    ProductName = p.Name,
                    Quantity = line.Qty,
                    UnitCost = line.UnitCost,
                    LineTotal = line.UnitCost * line.Qty
                });
            }
            purchase.TotalCost = purchase.Items.Sum(i => i.LineTotal);

            _db.Purchases.Add(purchase);
            await _db.SaveChangesAsync();

            // 3) Final reference number from the id
            purchase.ReferenceNo = "PUR-" + purchase.Id.ToString("D6");
            await _db.SaveChangesAsync();

            await tx.CommitAsync();

            return Json(new { ok = true, purchaseId = purchase.Id, referenceNo = purchase.ReferenceNo });
        }

        private JsonResult Fail(string message) => Json(new { ok = false, message });

        // ---------- helpers ----------
        private IQueryable<Purchase> BuildQuery(string? search, int? supplierId, DateTime? dateFrom, DateTime? dateTo)
        {
            var q = _db.Purchases.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim().ToLower();
                q = q.Where(p => p.ReferenceNo.ToLower().Contains(s)
                              || (p.SupplierInvoiceNo != null && p.SupplierInvoiceNo.ToLower().Contains(s))
                              || p.Supplier!.Name.ToLower().Contains(s));
            }

            if (supplierId.HasValue && supplierId.Value > 0)
                q = q.Where(p => p.SupplierId == supplierId.Value);

            if (dateFrom.HasValue)
            {
                var f = DateTime.SpecifyKind(dateFrom.Value.Date, DateTimeKind.Local).ToUniversalTime();
                q = q.Where(p => p.PurchaseDate >= f);
            }
            if (dateTo.HasValue)
            {
                var t = DateTime.SpecifyKind(dateTo.Value.Date.AddDays(1), DateTimeKind.Local).ToUniversalTime();
                q = q.Where(p => p.PurchaseDate < t);
            }

            return q;
        }

        private static IOrderedQueryable<Purchase> ApplySort(IQueryable<Purchase> q, string? sort, string? dir)
        {
            var desc = string.IsNullOrEmpty(sort) || string.Equals(dir, "desc", StringComparison.OrdinalIgnoreCase);

            IOrderedQueryable<Purchase> o = (sort ?? "").ToLower() switch
            {
                "referenceno" => desc ? q.OrderByDescending(p => p.ReferenceNo) : q.OrderBy(p => p.ReferenceNo),
                "supplier" => desc ? q.OrderByDescending(p => p.Supplier!.Name) : q.OrderBy(p => p.Supplier!.Name),
                "supplierinvoiceno" => desc ? q.OrderByDescending(p => p.SupplierInvoiceNo) : q.OrderBy(p => p.SupplierInvoiceNo),
                "itemcount" => desc ? q.OrderByDescending(p => p.Items.Count) : q.OrderBy(p => p.Items.Count),
                "totalcost" => desc ? q.OrderByDescending(p => p.TotalCost) : q.OrderBy(p => p.TotalCost),
                "receivedby" => desc ? q.OrderByDescending(p => p.ReceivedBy!.FullName) : q.OrderBy(p => p.ReceivedBy!.FullName),
                _ => desc ? q.OrderByDescending(p => p.PurchaseDate) : q.OrderBy(p => p.PurchaseDate)
            };
            return o.ThenByDescending(p => p.Id);
        }
    }
}