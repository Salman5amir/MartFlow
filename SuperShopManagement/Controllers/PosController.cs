using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SuperShopManagement.Data;
using SuperShopManagement.Models;
using SuperShopManagement.Security;

namespace SuperShopManagement.Controllers
{
    [HasPermission("Sales.Create")]
    public class PosController : Controller
    {
        private static readonly string[] PaymentMethods = { "Cash", "Card", "Mobile Banking" };
        private readonly AppDbContext _db;

        public PosController(AppDbContext db)
        {
            _db = db;
        }

        // ---------- the counter screen ----------
        public async Task<IActionResult> Index()
        {
            var categories = await _db.Categories.Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync();
            return View(categories);
        }

        // ---------- product search for the counter ----------
        [HttpGet]
        public async Task<IActionResult> SearchProducts(string? term, int? categoryId)
        {
            var q = _db.Products.Where(p => p.IsActive);

            if (!string.IsNullOrWhiteSpace(term))
            {
                var s = term.Trim().ToLower();
                q = q.Where(p => p.Name.ToLower().Contains(s)
                              || (p.Barcode != null && p.Barcode.ToLower().Contains(s)));
            }
            if (categoryId.HasValue && categoryId.Value > 0)
                q = q.Where(p => p.CategoryId == categoryId.Value);

            var list = await q.OrderBy(p => p.Name).Take(30)
                .Select(p => new
                {
                    id = p.Id,
                    name = p.Name,
                    barcode = p.Barcode,
                    price = p.SellPrice,
                    stock = p.StockQuantity,
                    unit = p.Unit,
                    imageUrl = p.ImageUrl
                })
                .ToListAsync();

            return Json(list);
        }

        // ---------- complete the sale ----------
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout([FromBody] CheckoutRequest req)
        {
            if (req == null || req.Items == null || req.Items.Count == 0)
                return Fail("The cart is empty.");

            if (!PaymentMethods.Contains(req.PaymentMethod))
                return Fail("Please choose a valid payment method.");

            var customerName = req.CustomerName?.Trim();
            var customerPhone = req.CustomerPhone?.Trim();
            var notes = req.Notes?.Trim();
            if (customerName?.Length > 100) return Fail("Customer name is too long.");
            if (customerPhone?.Length > 20) return Fail("Customer phone is too long.");
            if (notes?.Length > 300) return Fail("Notes are too long.");

            // Merge duplicate lines of the same product
            var lines = req.Items
                .GroupBy(i => i.ProductId)
                .Select(g => new { ProductId = g.Key, Qty = g.Sum(x => x.Quantity) })
                .ToList();

            if (lines.Any(l => l.Qty < 1 || l.Qty > 9999))
                return Fail("Quantities must be between 1 and 9999.");

            var ids = lines.Select(l => l.ProductId).ToList();
            var products = await _db.Products.AsNoTracking()
                .Where(p => ids.Contains(p.Id) && p.IsActive)
                .ToDictionaryAsync(p => p.Id);

            if (products.Count != lines.Count)
                return Fail("One or more products are no longer available.");

            // The SERVER calculates every amount from database prices
            var subTotal = lines.Sum(l => products[l.ProductId].SellPrice * l.Qty);
            var discount = Math.Round(req.Discount, 2);
            if (discount < 0 || discount > subTotal)
                return Fail("The discount must be between 0 and the subtotal.");

            var total = subTotal - discount;

            var paid = Math.Round(req.PaidAmount, 2);
            if (req.PaymentMethod == "Cash")
            {
                if (paid < total) return Fail("The cash received is less than the total.");
            }
            else
            {
                paid = total;
            }

            await using var tx = await _db.Database.BeginTransactionAsync();

            // 1) Reduce stock. The WHERE clause makes it atomic: if another cashier
            //    just sold the last items, 0 rows are updated and we stop.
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
                    return Fail($"Not enough stock for '{products[pid].Name}'.");
                }
            }

            // 2) Save the order and its lines
            var order = new Order
            {
                InvoiceNo = "TMP-" + Guid.NewGuid().ToString("N")[..20],
                Channel = "POS",
                Status = "Completed",
                CustomerName = string.IsNullOrWhiteSpace(customerName) ? null : customerName,
                CustomerPhone = string.IsNullOrWhiteSpace(customerPhone) ? null : customerPhone,
                SubTotal = subTotal,
                Discount = discount,
                Total = total,
                PaidAmount = paid,
                PaymentMethod = req.PaymentMethod,
                Notes = string.IsNullOrWhiteSpace(notes) ? null : notes,
                CashierId = CurrentUserId()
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

            // 3) The final invoice number comes from the order id
            order.InvoiceNo = "INV-" + order.Id.ToString("D6");
            await _db.SaveChangesAsync();

            await tx.CommitAsync();

            return Json(new
            {
                ok = true,
                orderId = order.Id,
                invoiceNo = order.InvoiceNo,
                change = paid - total
            });
        }

        private JsonResult Fail(string message) => Json(new { ok = false, message });

        private int CurrentUserId() =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
    }
}