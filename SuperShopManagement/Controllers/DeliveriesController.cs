using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SuperShopManagement.Data;
using SuperShopManagement.Helpers;
using SuperShopManagement.Models;
using SuperShopManagement.Security;

namespace SuperShopManagement.Controllers
{
    [HasPermission("Delivery.View")]
    public class DeliveriesController : Controller
    {
        private const int MaxExportRows = 50000;
        private readonly AppDbContext _db;

        public DeliveriesController(AppDbContext db)
        {
            _db = db;
        }

        // ---------- PAGE ----------
        public IActionResult Index() => View();

        // ---------- PACK AN ORDER (page) ----------
        [HttpGet, HasPermission("Delivery.Manage")]
        public async Task<IActionResult> Pack(int? orderId)
        {
            var vm = new PackViewModel
            {
                SelectedOrderId = orderId,
                // Online orders that staff confirmed and nobody has packed yet
                Orders = await _db.Orders
                    .Where(o => o.Channel == "Online" && o.Status == "Confirmed"
                                && !_db.Deliveries.Any(d => d.OrderId == o.Id))
                    .OrderBy(o => o.OrderDate)
                    .Select(o => new ReadyOrder
                    {
                        Id = o.Id,
                        InvoiceNo = o.InvoiceNo,
                        Customer = o.CustomerName,
                        Phone = o.CustomerPhone,
                        Address = o.DeliveryAddress,
                        Total = o.Total
                    })
                    .ToListAsync(),
                Riders = await _db.Users
                    .Where(u => u.IsActive && u.UserRole != null && u.UserRole.IsActive
                                && u.UserRole.RoleName == "Rider")
                    .OrderBy(u => u.FullName)
                    .Select(u => new RiderOption { Id = u.Id, Name = u.FullName })
                    .ToListAsync()
            };
            return View(vm);
        }

        // ---------- PACK AN ORDER (save) ----------
        [HttpPost, ValidateAntiForgeryToken, HasPermission("Delivery.Manage")]
        public async Task<IActionResult> Pack(int orderId, int riderId, string? latitude, string? longitude, string? note)
        {
            if (!double.TryParse(latitude, NumberStyles.Float, CultureInfo.InvariantCulture, out var lat) ||
                !double.TryParse(longitude, NumberStyles.Float, CultureInfo.InvariantCulture, out var lng) ||
                !double.IsFinite(lat) || !double.IsFinite(lng) ||
                lat < -90 || lat > 90 || lng < -180 || lng > 180)
                return Json(new { ok = false, message = "Please place the pin on the map." });

            var order = await _db.Orders.FirstOrDefaultAsync(o => o.Id == orderId);
            if (order == null || order.Channel != "Online")
                return Json(new { ok = false, message = "Online order not found." });
            if (order.Status != "Confirmed")
                return Json(new { ok = false, message = "Only confirmed orders can be packed." });
            if (await _db.Deliveries.AnyAsync(d => d.OrderId == orderId))
                return Json(new { ok = false, message = "This order is already packed." });

            var riderOk = await _db.Users.AnyAsync(u => u.Id == riderId && u.IsActive
                              && u.UserRole != null && u.UserRole.IsActive && u.UserRole.RoleName == "Rider");
            if (!riderOk)
                return Json(new { ok = false, message = "Please choose a rider." });

            note = note?.Trim();
            if (note?.Length > 200) note = note[..200];

            _db.Deliveries.Add(new Delivery
            {
                OrderId = orderId,
                RiderId = riderId,
                Status = "Packed",
                Latitude = lat,
                Longitude = lng,
                Note = string.IsNullOrWhiteSpace(note) ? null : note,
                PackedAt = DateTime.UtcNow
            });

            try { await _db.SaveChangesAsync(); }
            catch (DbUpdateException)
            {
                return Json(new { ok = false, message = "This order was just packed by someone else." });
            }

            return Json(new { ok = true, message = $"Invoice {order.InvoiceNo} is packed and assigned.", redirect = Url.Action("Index") });
        }

        // ---------- GRID DATA ----------
        [HttpGet]
        public async Task<IActionResult> GetData(string? search, string? status, DateTime? dateFrom, DateTime? dateTo,
                                                 string? sort = null, string? dir = null,
                                                 int page = 1, int size = 10)
        {
            size = Math.Clamp(size, 1, 100);
            var query = BuildQuery(search, status, dateFrom, dateTo);

            var total = await query.CountAsync();
            var lastPage = Math.Max(1, (int)Math.Ceiling(total / (double)size));
            page = Math.Clamp(page, 1, lastPage);

            var rows = await ApplySort(query, sort, dir)
                .Skip((page - 1) * size)
                .Take(size)
                .Select(d => new
                {
                    d.Id,
                    d.OrderId,
                    InvoiceNo = d.Order!.InvoiceNo,
                    CustomerName = d.Order.CustomerName,
                    CustomerPhone = d.Order.CustomerPhone,
                    Address = d.Order.DeliveryAddress,
                    OrderTotal = d.Order.Total,
                    Rider = d.Rider != null ? d.Rider.FullName : null,
                    d.Status,
                    d.PackedAt,
                    d.DeliveredAt
                })
                .ToListAsync();

            var data = rows.Select(d => new
            {
                id = d.Id,
                orderId = d.OrderId,
                invoiceNo = d.InvoiceNo,
                customer = d.CustomerName,
                phone = d.CustomerPhone,
                address = d.Address,
                total = d.OrderTotal,
                rider = d.Rider,
                status = d.Status,
                packedAt = d.PackedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm"),
                deliveredAt = d.DeliveredAt.HasValue ? d.DeliveredAt.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm") : ""
            });

            return Json(new { last_page = lastPage, last_row = total, data });
        }

        // ---------- EXPORT (all rows that match the filters) ----------
        private static readonly string[] ExportHeaders =
            { "Invoice", "Customer", "Phone", "Address", "Rider", "Status", "Packed", "Delivered", "Total (Tk)" };

        private async Task<List<string?[]>> LoadExportRows(string? search, string? status,
                                                           DateTime? dateFrom, DateTime? dateTo,
                                                           string? sort, string? dir)
        {
            var list = await ApplySort(BuildQuery(search, status, dateFrom, dateTo), sort, dir)
                .Take(MaxExportRows)
                .Select(d => new
                {
                    InvoiceNo = d.Order!.InvoiceNo,
                    CustomerName = d.Order.CustomerName,
                    CustomerPhone = d.Order.CustomerPhone,
                    Address = d.Order.DeliveryAddress,
                    OrderTotal = d.Order.Total,
                    Rider = d.Rider != null ? d.Rider.FullName : null,
                    d.Status,
                    d.PackedAt,
                    d.DeliveredAt
                })
                .ToListAsync();

            return list.Select(d => new string?[]
            {
                d.InvoiceNo,
                d.CustomerName,
                d.CustomerPhone,
                d.Address,
                d.Rider ?? "Not assigned",
                d.Status,
                d.PackedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm"),
                d.DeliveredAt.HasValue ? d.DeliveredAt.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm") : "",
                d.OrderTotal.ToString("N2")
            }).ToList();
        }

        [HttpGet]
        public async Task<IActionResult> ExportExcel(string? search, string? status, DateTime? dateFrom,
                                                     DateTime? dateTo, string? sort = null, string? dir = null)
        {
            var rows = await LoadExportRows(search, status, dateFrom, dateTo, sort, dir);
            return File(ExportHelper.ToExcel("Deliveries", ExportHeaders, rows),
                ExportHelper.ExcelContentType, $"deliveries-{DateTime.Now:yyyyMMdd-HHmm}.xlsx");
        }

        [HttpGet]
        public async Task<IActionResult> ExportPdf(string? search, string? status, DateTime? dateFrom,
                                                   DateTime? dateTo, string? sort = null, string? dir = null)
        {
            var rows = await LoadExportRows(search, status, dateFrom, dateTo, sort, dir);
            return File(ExportHelper.ToPdf("Deliveries", ExportHeaders, rows),
                "application/pdf", $"deliveries-{DateTime.Now:yyyyMMdd-HHmm}.pdf");
        }

        // ---------- helpers ----------
        private IQueryable<Delivery> BuildQuery(string? search, string? status, DateTime? dateFrom, DateTime? dateTo)
        {
            var q = _db.Deliveries.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim().ToLower();
                q = q.Where(d => d.Order!.InvoiceNo.ToLower().Contains(s)
                              || (d.Order.CustomerName != null && d.Order.CustomerName.ToLower().Contains(s))
                              || (d.Order.CustomerPhone != null && d.Order.CustomerPhone.Contains(s))
                              || (d.Rider != null && d.Rider.FullName.ToLower().Contains(s)));
            }

            if (!string.IsNullOrWhiteSpace(status))
                q = q.Where(d => d.Status == status);

            if (dateFrom.HasValue)
            {
                var f = DateTime.SpecifyKind(dateFrom.Value.Date, DateTimeKind.Local).ToUniversalTime();
                q = q.Where(d => d.PackedAt >= f);
            }
            if (dateTo.HasValue)
            {
                var t = DateTime.SpecifyKind(dateTo.Value.Date.AddDays(1), DateTimeKind.Local).ToUniversalTime();
                q = q.Where(d => d.PackedAt < t);
            }

            return q;
        }

        // Newest first unless the user clicks a column header (only these names are accepted)
        private static IOrderedQueryable<Delivery> ApplySort(IQueryable<Delivery> q, string? sort, string? dir)
        {
            var desc = string.IsNullOrEmpty(sort) || string.Equals(dir, "desc", StringComparison.OrdinalIgnoreCase);

            IOrderedQueryable<Delivery> o = (sort ?? "").ToLower() switch
            {
                "invoiceno" => desc ? q.OrderByDescending(x => x.Order!.InvoiceNo) : q.OrderBy(x => x.Order!.InvoiceNo),
                "customer" => desc ? q.OrderByDescending(x => x.Order!.CustomerName) : q.OrderBy(x => x.Order!.CustomerName),
                "rider" => desc ? q.OrderByDescending(x => x.Rider!.FullName) : q.OrderBy(x => x.Rider!.FullName),
                "status" => desc ? q.OrderByDescending(x => x.Status) : q.OrderBy(x => x.Status),
                "total" => desc ? q.OrderByDescending(x => x.Order!.Total) : q.OrderBy(x => x.Order!.Total),
                "deliveredat" => desc ? q.OrderByDescending(x => x.DeliveredAt) : q.OrderBy(x => x.DeliveredAt),
                _ => desc ? q.OrderByDescending(x => x.PackedAt) : q.OrderBy(x => x.PackedAt)
            };
            return o.ThenByDescending(x => x.Id);
        }
    }
}