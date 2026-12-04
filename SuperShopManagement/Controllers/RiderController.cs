using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SuperShopManagement.Data;
using SuperShopManagement.Helpers;
using SuperShopManagement.Models;
using SuperShopManagement.Security;

namespace SuperShopManagement.Controllers
{
    [HasPermission("Delivery.Rider")]
    public class RiderController : Controller
    {
        private const int MaxExportRows = 50000;
        private readonly AppDbContext _db;

        public RiderController(AppDbContext db)
        {
            _db = db;
        }

        private int CurrentUserId() =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

        // ---------- PAGE ----------
        public IActionResult Index() => View();

        // ---------- GRID DATA (only this rider's deliveries) ----------
        [HttpGet]
        public async Task<IActionResult> GetData(string? search, string? status,
                                                 string? sort = null, string? dir = null,
                                                 int page = 1, int size = 10)
        {
            size = Math.Clamp(size, 1, 100);
            var query = BuildQuery(search, status);

            var total = await query.CountAsync();
            var lastPage = Math.Max(1, (int)Math.Ceiling(total / (double)size));
            page = Math.Clamp(page, 1, lastPage);

            var rows = await ApplySort(query, sort, dir)
                .Skip((page - 1) * size)
                .Take(size)
                .Select(d => new
                {
                    d.Id,
                    InvoiceNo = d.Order!.InvoiceNo,
                    CustomerName = d.Order.CustomerName,
                    CustomerPhone = d.Order.CustomerPhone,
                    Address = d.Order.DeliveryAddress,
                    OrderTotal = d.Order.Total,
                    OrderStatus = d.Order.Status,
                    d.Status,
                    d.Note,
                    d.Latitude,
                    d.Longitude,
                    d.PackedAt,
                    d.DeliveredAt
                })
                .ToListAsync();

            var data = rows.Select(d => new
            {
                id = d.Id,
                invoiceNo = d.InvoiceNo,
                customer = d.CustomerName,
                phone = d.CustomerPhone,
                address = d.Address,
                note = d.Note,
                total = d.OrderTotal,
                orderStatus = d.OrderStatus,
                status = d.Status,
                lat = d.Latitude,
                lng = d.Longitude,
                packedAt = d.PackedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm"),
                deliveredAt = d.DeliveredAt.HasValue ? d.DeliveredAt.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm") : ""
            });

            return Json(new { last_page = lastPage, last_row = total, data });
        }

        // ---------- EXPORT ----------
        private static readonly string[] ExportHeaders =
            { "Invoice", "Customer", "Phone", "Address", "Note", "Status", "Packed", "Delivered", "Cash to collect (Tk)" };

        private async Task<List<string?[]>> LoadExportRows(string? search, string? status, string? sort, string? dir)
        {
            var list = await ApplySort(BuildQuery(search, status), sort, dir)
                .Take(MaxExportRows)
                .Select(d => new
                {
                    InvoiceNo = d.Order!.InvoiceNo,
                    CustomerName = d.Order.CustomerName,
                    CustomerPhone = d.Order.CustomerPhone,
                    Address = d.Order.DeliveryAddress,
                    OrderTotal = d.Order.Total,
                    d.Status,
                    d.Note,
                    d.PackedAt,
                    d.DeliveredAt
                })
                .ToListAsync();

            return list.Select(d => new string?[]
            {
                d.InvoiceNo, d.CustomerName, d.CustomerPhone, d.Address, d.Note, d.Status,
                d.PackedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm"),
                d.DeliveredAt.HasValue ? d.DeliveredAt.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm") : "",
                d.OrderTotal.ToString("N2")
            }).ToList();
        }

        [HttpGet]
        public async Task<IActionResult> ExportExcel(string? search, string? status,
                                                     string? sort = null, string? dir = null)
        {
            var rows = await LoadExportRows(search, status, sort, dir);
            return File(ExportHelper.ToExcel("My deliveries", ExportHeaders, rows),
                ExportHelper.ExcelContentType, $"my-deliveries-{DateTime.Now:yyyyMMdd-HHmm}.xlsx");
        }

        [HttpGet]
        public async Task<IActionResult> ExportPdf(string? search, string? status,
                                                   string? sort = null, string? dir = null)
        {
            var rows = await LoadExportRows(search, status, sort, dir);
            return File(ExportHelper.ToPdf("My deliveries", ExportHeaders, rows),
                "application/pdf", $"my-deliveries-{DateTime.Now:yyyyMMdd-HHmm}.pdf");
        }

        // ---------- START: Packed -> Out for delivery ----------
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Start(int id)
        {
            var me = CurrentUserId();
            var d = await _db.Deliveries.Include(x => x.Order)
                .FirstOrDefaultAsync(x => x.Id == id && x.RiderId == me);

            if (d == null) return Json(new { ok = false, message = "Delivery not found." });
            if (d.Order!.Status != "Confirmed")
                return Json(new { ok = false, message = "This order is no longer active. It may have been cancelled." });
            if (d.Status != "Packed")
                return Json(new { ok = false, message = "This delivery has already started." });

            d.Status = "Out for delivery";
            d.OutForDeliveryAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            return Json(new { ok = true, message = $"Invoice {d.Order.InvoiceNo} is out for delivery." });
        }

        // ---------- DELIVERED: Out for delivery -> Delivered (order becomes Completed) ----------
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Deliver(int id)
        {
            var me = CurrentUserId();
            var d = await _db.Deliveries.Include(x => x.Order)
                .FirstOrDefaultAsync(x => x.Id == id && x.RiderId == me);

            if (d == null) return Json(new { ok = false, message = "Delivery not found." });
            if (d.Order!.Status != "Confirmed")
                return Json(new { ok = false, message = "This order is no longer active. It may have been cancelled." });
            if (d.Status != "Out for delivery")
                return Json(new { ok = false, message = "Start the delivery first." });

            d.Status = "Delivered";
            d.DeliveredAt = DateTime.UtcNow;

            d.Order.Status = "Completed";
            d.Order.PaidAmount = d.Order.Total;      // cash collected on delivery

            await _db.SaveChangesAsync();           // one save = one transaction

            return Json(new { ok = true, message = $"Invoice {d.Order.InvoiceNo} was delivered. Thank you!" });
        }

        // ---------- helpers ----------
        private IQueryable<Delivery> BuildQuery(string? search, string? status)
        {
            var me = CurrentUserId();
            var q = _db.Deliveries.Where(d => d.RiderId == me);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim().ToLower();
                q = q.Where(d => d.Order!.InvoiceNo.ToLower().Contains(s)
                              || (d.Order.CustomerName != null && d.Order.CustomerName.ToLower().Contains(s))
                              || (d.Order.CustomerPhone != null && d.Order.CustomerPhone.Contains(s)));
            }

            if (!string.IsNullOrWhiteSpace(status))
                q = q.Where(d => d.Status == status);

            return q;
        }

        // Unfinished deliveries first, then newest, unless a column header is clicked
        private static IOrderedQueryable<Delivery> ApplySort(IQueryable<Delivery> q, string? sort, string? dir)
        {
            if (string.IsNullOrEmpty(sort))
                return q.OrderBy(x => x.Status == "Delivered" ? 1 : 0)
                        .ThenByDescending(x => x.PackedAt)
                        .ThenByDescending(x => x.Id);

            var desc = string.Equals(dir, "desc", StringComparison.OrdinalIgnoreCase);

            IOrderedQueryable<Delivery> o = sort.ToLower() switch
            {
                "invoiceno" => desc ? q.OrderByDescending(x => x.Order!.InvoiceNo) : q.OrderBy(x => x.Order!.InvoiceNo),
                "customer" => desc ? q.OrderByDescending(x => x.Order!.CustomerName) : q.OrderBy(x => x.Order!.CustomerName),
                "status" => desc ? q.OrderByDescending(x => x.Status) : q.OrderBy(x => x.Status),
                "total" => desc ? q.OrderByDescending(x => x.Order!.Total) : q.OrderBy(x => x.Order!.Total),
                _ => desc ? q.OrderByDescending(x => x.PackedAt) : q.OrderBy(x => x.PackedAt)
            };
            return o.ThenByDescending(x => x.Id);
        }
    }
}