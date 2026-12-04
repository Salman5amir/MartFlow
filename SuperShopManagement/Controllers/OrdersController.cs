using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SuperShopManagement.Data;
using SuperShopManagement.Helpers;
using SuperShopManagement.Security;

namespace SuperShopManagement.Controllers
{
    [HasPermission("Sales.View")]
    public class OrdersController : Controller
    {
        private const int MaxExportRows = 50000;
        private readonly AppDbContext _db;

        public OrdersController(AppDbContext db)
        {
            _db = db;
        }

        // Admin and anyone with Sales.ViewAll sees every order; others see only their own
        private bool SeeAll => User.IsInRole("Admin") || User.HasClaim("Permission", "Sales.ViewAll");

        private int CurrentUserId() =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

        // ---------- PAGE ----------
        public IActionResult Index() => View();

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
                .Select(o => new
                {
                    o.Id,
                    HasDelivery = _db.Deliveries.Any(x => x.OrderId == o.Id),
                    o.InvoiceNo,
                    o.OrderDate,
                    o.CustomerName,
                    o.Channel,
                    ItemCount = o.Items.Count,
                    o.Total,
                    o.PaymentMethod,
                    o.Status,
                    Cashier = o.Cashier != null ? o.Cashier.FullName : null
                })
                .ToListAsync();

            var data = rows.Select(o => new
            {
                id = o.Id,
                hasDelivery = o.HasDelivery,
                invoiceNo = o.InvoiceNo,
                orderDate = o.OrderDate.ToLocalTime().ToString("yyyy-MM-dd HH:mm"),
                customer = string.IsNullOrWhiteSpace(o.CustomerName) ? "Walk-in" : o.CustomerName,
                channel = o.Channel,
                itemCount = o.ItemCount,
                total = o.Total,
                paymentMethod = o.PaymentMethod,
                status = o.Status,
                cashier = o.Cashier
            });

            return Json(new { last_page = lastPage, last_row = total, data });
        }

        // ---------- EXPORT (all rows that match the filters) ----------
        private static readonly string[] ExportHeaders =
            { "Invoice", "Date", "Customer", "Channel", "Items", "Total (Tk)", "Payment", "Status", "Cashier" };

        private async Task<List<string?[]>> LoadExportRows(string? search, string? status,
                                                           DateTime? dateFrom, DateTime? dateTo,
                                                           string? sort, string? dir)
        {
            var list = await ApplySort(BuildQuery(search, status, dateFrom, dateTo), sort, dir)
                .Take(MaxExportRows)
                .Select(o => new
                {
                    o.InvoiceNo,
                    o.OrderDate,
                    o.CustomerName,
                    o.Channel,
                    ItemCount = o.Items.Count,
                    o.Total,
                    o.PaymentMethod,
                    o.Status,
                    Cashier = o.Cashier != null ? o.Cashier.FullName : null
                })
                .ToListAsync();

            return list.Select(o => new string?[]
            {
                o.InvoiceNo,
                o.OrderDate.ToLocalTime().ToString("yyyy-MM-dd HH:mm"),
                string.IsNullOrWhiteSpace(o.CustomerName) ? "Walk-in" : o.CustomerName,
                o.Channel, o.ItemCount.ToString(), o.Total.ToString("N2"),
                o.PaymentMethod, o.Status, o.Cashier
            }).ToList();
        }

        [HttpGet]
        public async Task<IActionResult> ExportExcel(string? search, string? status, DateTime? dateFrom,
                                                     DateTime? dateTo, string? sort = null, string? dir = null)
        {
            var rows = await LoadExportRows(search, status, dateFrom, dateTo, sort, dir);
            return File(ExportHelper.ToExcel("Orders", ExportHeaders, rows),
                ExportHelper.ExcelContentType, $"orders-{DateTime.Now:yyyyMMdd-HHmm}.xlsx");
        }

        [HttpGet]
        public async Task<IActionResult> ExportPdf(string? search, string? status, DateTime? dateFrom,
                                                   DateTime? dateTo, string? sort = null, string? dir = null)
        {
            var rows = await LoadExportRows(search, status, dateFrom, dateTo, sort, dir);
            return File(ExportHelper.ToPdf("Orders", ExportHeaders, rows),
                "application/pdf", $"orders-{DateTime.Now:yyyyMMdd-HHmm}.pdf");
        }

        // ---------- INVOICE ----------
        public async Task<IActionResult> Invoice(int id)
        {
            var order = await _db.Orders
                .Include(o => o.Items)
                .Include(o => o.Cashier)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null) return NotFound();
            if (!SeeAll && order.CashierId != CurrentUserId()) return Forbid();

            ViewBag.Company = await _db.Companies.FirstOrDefaultAsync();
            return View(order);
        }

        // ---------- CANCEL AN ORDER (puts the stock back) ----------
        [HttpPost, ValidateAntiForgeryToken, HasPermission("Sales.Cancel")]
        public async Task<IActionResult> Cancel(int id, string? reason)
        {
            var order = await _db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id);
            if (order == null) return Json(new { ok = false, message = "Order not found." });
            if (order.Status == "Cancelled") return Json(new { ok = false, message = "This order is already cancelled." });

            reason = reason?.Trim();
            if (reason?.Length > 200) reason = reason[..200];

            await using var tx = await _db.Database.BeginTransactionAsync();

            foreach (var item in order.Items)
            {
                var pid = item.ProductId;
                var qty = item.Quantity;
                await _db.Products
                    .Where(p => p.Id == pid)
                    .ExecuteUpdateAsync(s => s.SetProperty(p => p.StockQuantity, p => p.StockQuantity + qty));
            }

            order.Status = "Cancelled";
            order.CancelledAt = DateTime.UtcNow;
            order.CancelReason = string.IsNullOrWhiteSpace(reason) ? null : reason;
            await _db.SaveChangesAsync();

            await tx.CommitAsync();
            return Json(new { ok = true, message = $"Invoice {order.InvoiceNo} was cancelled and the stock was restored." });
        }

        // ---------- ONLINE ORDER STATUS: Pending -> Confirmed -> Completed ----------
        [HttpPost, ValidateAntiForgeryToken, HasPermission("Sales.Process")]
        public async Task<IActionResult> UpdateStatus(int id, string status)
        {
            var order = await _db.Orders.FirstOrDefaultAsync(o => o.Id == id);
            if (order == null) return Json(new { ok = false, message = "Order not found." });

            if (status == "Completed" && order.Channel == "Online" &&
                await _db.Deliveries.AnyAsync(d => d.OrderId == order.Id))
                return Json(new { ok = false, message = "This order is in delivery. The rider marks it as delivered." });

            var allowed = (order.Status, status) is ("Pending", "Confirmed") or ("Confirmed", "Completed");
            if (!allowed)
                return Json(new { ok = false, message = "This status change is not allowed." });

            order.Status = status;
            if (status == "Completed")
                order.PaidAmount = order.Total;     // the cash was collected on delivery

            await _db.SaveChangesAsync();
            return Json(new { ok = true, message = $"Invoice {order.InvoiceNo} is now {status}." });
        }

        // ---------- helpers ----------
        private IQueryable<Models.Order> BuildQuery(string? search, string? status, DateTime? dateFrom, DateTime? dateTo)
        {
            var q = _db.Orders.AsQueryable();

            if (!SeeAll)
            {
                var me = CurrentUserId();
                q = q.Where(o => o.CashierId == me);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim().ToLower();
                q = q.Where(o => o.InvoiceNo.ToLower().Contains(s)
                              || (o.CustomerName != null && o.CustomerName.ToLower().Contains(s))
                              || (o.CustomerPhone != null && o.CustomerPhone.Contains(s)));
            }

            if (!string.IsNullOrWhiteSpace(status))
                q = q.Where(o => o.Status == status);

            if (dateFrom.HasValue)
            {
                var f = DateTime.SpecifyKind(dateFrom.Value.Date, DateTimeKind.Local).ToUniversalTime();
                q = q.Where(o => o.OrderDate >= f);
            }
            if (dateTo.HasValue)
            {
                var t = DateTime.SpecifyKind(dateTo.Value.Date.AddDays(1), DateTimeKind.Local).ToUniversalTime();
                q = q.Where(o => o.OrderDate < t);
            }

            return q;
        }

        // Newest first unless the user clicks a column header
        private static IOrderedQueryable<Models.Order> ApplySort(IQueryable<Models.Order> q, string? sort, string? dir)
        {
            var desc = string.IsNullOrEmpty(sort) || string.Equals(dir, "desc", StringComparison.OrdinalIgnoreCase);

            IOrderedQueryable<Models.Order> o = (sort ?? "").ToLower() switch
            {
                "invoiceno" => desc ? q.OrderByDescending(x => x.InvoiceNo) : q.OrderBy(x => x.InvoiceNo),
                "customer" => desc ? q.OrderByDescending(x => x.CustomerName) : q.OrderBy(x => x.CustomerName),
                "itemcount" => desc ? q.OrderByDescending(x => x.Items.Count) : q.OrderBy(x => x.Items.Count),
                "total" => desc ? q.OrderByDescending(x => x.Total) : q.OrderBy(x => x.Total),
                "paymentmethod" => desc ? q.OrderByDescending(x => x.PaymentMethod) : q.OrderBy(x => x.PaymentMethod),
                "status" => desc ? q.OrderByDescending(x => x.Status) : q.OrderBy(x => x.Status),
                "cashier" => desc ? q.OrderByDescending(x => x.Cashier!.FullName) : q.OrderBy(x => x.Cashier!.FullName),
                _ => desc ? q.OrderByDescending(x => x.OrderDate) : q.OrderBy(x => x.OrderDate)
            };
            return o.ThenByDescending(x => x.Id);
        }
    }
}