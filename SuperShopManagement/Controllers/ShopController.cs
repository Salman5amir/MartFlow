using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SuperShopManagement.Data;
using SuperShopManagement.Helpers;
using SuperShopManagement.Models;

namespace SuperShopManagement.Controllers
{
    // Public pages carry [AllowAnonymous]. Every other action needs a logged-in user
    // because the site-wide fallback policy already requires login.
    public class ShopController : Controller
    {
        private const decimal DeliveryFee = 60m;
        private const decimal FreeDeliveryOver = 1000m;
        private const int MaxExportRows = 50000;

        private readonly AppDbContext _db;

        public ShopController(AppDbContext db)
        {
            _db = db;
        }

        private int CurrentUserId() =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

        private JsonResult Fail(string message) => Json(new { ok = false, message });

        // =====================================================================
        // PUBLIC: browse and cart
        // =====================================================================
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            var cats = await _db.Categories
                .Where(c => c.IsActive && c.Products.Any(p => p.IsActive))
                .OrderBy(c => c.Name)
                .ToListAsync();
            return View(cats);
        }

        // Product list for the shop (server-side pagination, search, category, sort)
        [AllowAnonymous, HttpGet]
        public async Task<IActionResult> Products(string? search, int? categoryId, string? sort,
                                                  int page = 1, int size = 12)
        {
            size = Math.Clamp(size, 1, 48);

            var q = _db.Products.Where(p => p.IsActive && p.Category!.IsActive);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim().ToLower();
                q = q.Where(p => p.Name.ToLower().Contains(s)
                              || (p.Barcode != null && p.Barcode.ToLower().Contains(s)));
            }
            if (categoryId.HasValue && categoryId.Value > 0)
                q = q.Where(p => p.CategoryId == categoryId.Value);

            var total = await q.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)size));
            page = Math.Clamp(page, 1, totalPages);

            IOrderedQueryable<Product> ordered = (sort ?? "").ToLower() switch
            {
                "priceasc" => q.OrderBy(p => p.SellPrice),
                "pricedesc" => q.OrderByDescending(p => p.SellPrice),
                "newest" => q.OrderByDescending(p => p.CreatedAt),
                _ => q.OrderBy(p => p.Name)
            };

            var items = await ordered.ThenBy(p => p.Id)
                .Skip((page - 1) * size)
                .Take(size)
                .Select(p => new
                {
                    id = p.Id,
                    name = p.Name,
                    category = p.Category!.Name,
                    price = p.SellPrice,
                    stock = p.StockQuantity,
                    unit = p.Unit,
                    imageUrl = p.ImageUrl
                })
                .ToListAsync();

            return Json(new { page, totalPages, total, items });
        }

        [AllowAnonymous]
        public IActionResult Cart() => View();

        // Details of the products in the browser's cart (ids only come from the browser)
        [AllowAnonymous, HttpGet]
        public async Task<IActionResult> CartItems(string? ids)
        {
            var list = (ids ?? "")
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(s => int.TryParse(s, out var n) ? n : 0)
                .Where(n => n > 0)
                .Distinct()
                .Take(50)
                .ToList();

            var items = await _db.Products
                .Where(p => list.Contains(p.Id) && p.IsActive && p.Category!.IsActive)
                .Select(p => new
                {
                    id = p.Id,
                    name = p.Name,
                    price = p.SellPrice,
                    stock = p.StockQuantity,
                    unit = p.Unit,
                    imageUrl = p.ImageUrl
                })
                .ToListAsync();

            return Json(new { items, deliveryFee = DeliveryFee, freeOver = FreeDeliveryOver });
        }

        // =====================================================================
        // LOGGED-IN: checkout
        // =====================================================================
        [HttpGet]
        public async Task<IActionResult> Checkout()
        {
            var me = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == CurrentUserId());
            ViewBag.Name = me?.FullName;
            ViewBag.Phone = me?.Phone;
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> PlaceOrder([FromBody] PlaceOrderRequest req)
        {
            if (req == null || req.Items == null || req.Items.Count == 0)
                return Fail("Your cart is empty.");

            var me = CurrentUserId();
            if (me == 0 || !await _db.Users.AnyAsync(u => u.Id == me && u.IsActive))
                return Fail("Please log in again.");

            var name = req.FullName?.Trim();
            var phone = req.Phone?.Trim();
            var address = req.Address?.Trim();
            var notes = req.Notes?.Trim();

            if (string.IsNullOrWhiteSpace(name) || name.Length > 100)
                return Fail("Please enter your name (up to 100 characters).");
            if (string.IsNullOrWhiteSpace(phone) || !Regex.IsMatch(phone, @"^[0-9+\-\s]{7,20}$"))
                return Fail("Please enter a valid phone number.");
            if (string.IsNullOrWhiteSpace(address) || address.Length < 10 || address.Length > 300)
                return Fail("Please enter a full delivery address (10 to 300 characters).");
            if (notes?.Length > 300)
                return Fail("The note is too long.");

            // Merge duplicate lines of the same product
            var lines = req.Items
                .GroupBy(i => i.ProductId)
                .Select(g => new { ProductId = g.Key, Qty = g.Sum(x => x.Quantity) })
                .ToList();

            if (lines.Any(l => l.Qty < 1 || l.Qty > 99))
                return Fail("Each product can be ordered in quantities of 1 to 99.");

            var ids = lines.Select(l => l.ProductId).ToList();
            var products = await _db.Products.AsNoTracking()
                .Where(p => ids.Contains(p.Id) && p.IsActive && p.Category!.IsActive)
                .ToDictionaryAsync(p => p.Id);

            if (products.Count != lines.Count)
                return Fail("One or more products are no longer available. Please check your cart.");

            // The SERVER calculates every amount from database prices
            var subTotal = lines.Sum(l => products[l.ProductId].SellPrice * l.Qty);
            var fee = subTotal >= FreeDeliveryOver ? 0m : DeliveryFee;
            var total = subTotal + fee;

            await using var tx = await _db.Database.BeginTransactionAsync();

            // 1) Reserve the stock. The WHERE clause makes it atomic: if someone just bought
            //    the last items, 0 rows are updated and we stop.
            foreach (var line in lines)
            {
                var pid = line.ProductId;
                var qty = line.Qty;

                var affected = await _db.Products
                    .Where(p => p.Id == pid && p.StockQuantity >= qty)
                    .ExecuteUpdateAsync(s => s.SetProperty(p => p.StockQuantity, p => p.StockQuantity - qty));

                if (affected == 0)
                {
                    await tx.RollbackAsync();
                    return Fail($"Sorry, there is not enough stock of '{products[pid].Name}'.");
                }
            }

            // 2) Save the order
            var order = new Order
            {
                InvoiceNo = "TMP-" + Guid.NewGuid().ToString("N")[..20],
                Channel = "Online",
                Status = "Pending",
                CustomerId = me,
                CustomerName = name,
                CustomerPhone = phone,
                DeliveryAddress = address,
                DeliveryFee = fee,
                SubTotal = subTotal,
                Discount = 0,
                Total = total,
                PaidAmount = 0,                       // cash is collected on delivery
                PaymentMethod = "Cash on Delivery",
                Notes = string.IsNullOrWhiteSpace(notes) ? null : notes
            };

            foreach (var line in lines)
            {
                var p = products[line.ProductId];
                order.Items.Add(new OrderItem
                {
                    ProductId = p.Id,
                    ProductName = p.Name,
                    UnitPrice = p.SellPrice,
                    UnitCost = p.CostPrice,
                    Quantity = line.Qty,
                    LineTotal = p.SellPrice * line.Qty
                });
            }

            _db.Orders.Add(order);
            await _db.SaveChangesAsync();

            // 3) Final invoice number from the order id
            order.InvoiceNo = "INV-" + order.Id.ToString("D6");
            await _db.SaveChangesAsync();

            await tx.CommitAsync();

            return Json(new { ok = true, orderId = order.Id, invoiceNo = order.InvoiceNo });
        }

        // =====================================================================
        // LOGGED-IN: my orders
        // =====================================================================
        [HttpGet]
        public IActionResult MyOrders() => View();

        [HttpGet]
        public async Task<IActionResult> MyOrdersData(string? search, string? status, string? sort, string? dir,
                                                      int page = 1, int size = 10)
        {
            size = Math.Clamp(size, 1, 100);
            var query = MyQuery(search, status);

            var total = await query.CountAsync();
            var lastPage = Math.Max(1, (int)Math.Ceiling(total / (double)size));
            page = Math.Clamp(page, 1, lastPage);

            var rows = await MySort(query, sort, dir)
                .Skip((page - 1) * size)
                .Take(size)
                .Select(o => new { o.Id, o.InvoiceNo, o.OrderDate, ItemCount = o.Items.Count, o.Total, o.Status })
                .ToListAsync();

            var data = rows.Select(o => new
            {
                id = o.Id,
                invoiceNo = o.InvoiceNo,
                orderDate = o.OrderDate.ToLocalTime().ToString("yyyy-MM-dd HH:mm"),
                itemCount = o.ItemCount,
                total = o.Total,
                status = o.Status
            });

            return Json(new { last_page = lastPage, last_row = total, data });
        }

        private static readonly string[] MyExportHeaders = { "Order", "Date", "Items", "Total (Tk)", "Status" };

        private async Task<List<string?[]>> LoadMyExportRows(string? search, string? status, string? sort, string? dir)
        {
            var list = await MySort(MyQuery(search, status), sort, dir)
                .Take(MaxExportRows)
                .Select(o => new { o.InvoiceNo, o.OrderDate, ItemCount = o.Items.Count, o.Total, o.Status })
                .ToListAsync();

            return list.Select(o => new string?[]
            {
                o.InvoiceNo, o.OrderDate.ToLocalTime().ToString("yyyy-MM-dd HH:mm"),
                o.ItemCount.ToString(), o.Total.ToString("N2"), o.Status
            }).ToList();
        }

        [HttpGet]
        public async Task<IActionResult> MyOrdersExcel(string? search, string? status, string? sort, string? dir)
        {
            var rows = await LoadMyExportRows(search, status, sort, dir);
            return File(ExportHelper.ToExcel("My orders", MyExportHeaders, rows),
                ExportHelper.ExcelContentType, $"my-orders-{DateTime.Now:yyyyMMdd-HHmm}.xlsx");
        }

        [HttpGet]
        public async Task<IActionResult> MyOrdersPdf(string? search, string? status, string? sort, string? dir)
        {
            var rows = await LoadMyExportRows(search, status, sort, dir);
            return File(ExportHelper.ToPdf("My orders", MyExportHeaders, rows),
                "application/pdf", $"my-orders-{DateTime.Now:yyyyMMdd-HHmm}.pdf");
        }

        // A customer can open only their own orders (others get "not found")
        [HttpGet]
        public async Task<IActionResult> OrderDetails(int id)
        {
            var order = await _db.Orders
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == id && o.CustomerId == CurrentUserId());

            if (order == null) return NotFound();

            ViewBag.Delivery = await _db.Deliveries.AsNoTracking()
                .Include(d => d.Rider)
                .FirstOrDefaultAsync(d => d.OrderId == order.Id);
            return View(order);
        }

        // A customer can cancel only their own order, and only while it is still Pending
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelMyOrder(int id)
        {
            var order = await _db.Orders.Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == id && o.CustomerId == CurrentUserId());

            if (order == null) return Fail("Order not found.");
            if (order.Status != "Pending")
                return Fail("Only orders that are still pending can be cancelled. Please contact the shop.");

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
            order.CancelReason = "Cancelled by the customer";
            await _db.SaveChangesAsync();

            await tx.CommitAsync();
            return Json(new { ok = true, message = "Your order was cancelled." });
        }

        // ---------- helpers ----------
        private IQueryable<Order> MyQuery(string? search, string? status)
        {
            var me = CurrentUserId();
            var q = _db.Orders.Where(o => o.CustomerId == me);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim().ToLower();
                q = q.Where(o => o.InvoiceNo.ToLower().Contains(s));
            }
            if (!string.IsNullOrWhiteSpace(status))
                q = q.Where(o => o.Status == status);

            return q;
        }

        private static IOrderedQueryable<Order> MySort(IQueryable<Order> q, string? sort, string? dir)
        {
            var desc = string.IsNullOrEmpty(sort) || string.Equals(dir, "desc", StringComparison.OrdinalIgnoreCase);

            IOrderedQueryable<Order> o = (sort ?? "").ToLower() switch
            {
                "invoiceno" => desc ? q.OrderByDescending(x => x.InvoiceNo) : q.OrderBy(x => x.InvoiceNo),
                "itemcount" => desc ? q.OrderByDescending(x => x.Items.Count) : q.OrderBy(x => x.Items.Count),
                "total" => desc ? q.OrderByDescending(x => x.Total) : q.OrderBy(x => x.Total),
                "status" => desc ? q.OrderByDescending(x => x.Status) : q.OrderBy(x => x.Status),
                _ => desc ? q.OrderByDescending(x => x.OrderDate) : q.OrderBy(x => x.OrderDate)
            };
            return o.ThenByDescending(x => x.Id);
        }
    }
}