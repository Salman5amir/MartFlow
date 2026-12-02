using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SuperShopManagement.Data;
using SuperShopManagement.Helpers;
using SuperShopManagement.Models;
using SuperShopManagement.Security;

namespace SuperShopManagement.Controllers
{
    // Everything a report page or export can ask for, bound from the query string
    public class ReportQuery
    {
        public string? From { get; set; }
        public string? To { get; set; }
        public string? Group { get; set; }
        public string? Search { get; set; }
        public int? CategoryId { get; set; }
        public bool IncludeInactive { get; set; }
        public int Target { get; set; } = 14;
        public string? Sort { get; set; }
        public string? Dir { get; set; }
        public int Page { get; set; } = 1;
        public int Size { get; set; } = 10;
    }

    [HasPermission("Reports.View")]
    public class ReportsController : Controller
    {
        private const int MaxRows = 100000;
        private const int SalesWindowDays = 30;
        private readonly AppDbContext _db;

        public ReportsController(AppDbContext db)
        {
            _db = db;
        }

        // ---------- row shapes ----------
        private class SaleRow
        {
            public int Id { get; set; }
            public DateTime Date { get; set; }             // shop-local time
            public decimal SubTotal { get; set; }
            public decimal Discount { get; set; }
            public decimal DeliveryFee { get; set; }
            public decimal Total { get; set; }
            public decimal Cost { get; set; }
            public string Channel { get; set; } = "";
            public string Payment { get; set; } = "";
            public int? CashierId { get; set; }
        }

        private class PeriodRow
        {
            public DateTime Start { get; set; }
            public string Label { get; set; } = "";
            public int Orders { get; set; }
            public decimal Gross { get; set; }
            public decimal Discount { get; set; }
            public decimal DeliveryFees { get; set; }
            public decimal Net { get; set; }
            public decimal Cost { get; set; }
            public decimal Profit { get; set; }
            public decimal Margin { get; set; }
        }

        private class StaffRow
        {
            public string Name { get; set; } = "";
            public int Orders { get; set; }
            public decimal Net { get; set; }
            public decimal Profit { get; set; }
            public decimal Average { get; set; }
        }

        private class ProductSalesRow
        {
            public int ProductId { get; set; }
            public string Name { get; set; } = "";
            public int Quantity { get; set; }
            public decimal Revenue { get; set; }
            public decimal Cost { get; set; }
        }

        private class RestockRow
        {
            public string Name { get; set; } = "";
            public string Category { get; set; } = "";
            public int Stock { get; set; }
            public string Unit { get; set; } = "";
            public int Sold { get; set; }
            public double PerDay { get; set; }
            public double DaysLeft { get; set; }
            public int Suggested { get; set; }
            public decimal UnitCost { get; set; }
            public decimal EstCost { get; set; }
            public string Urgency { get; set; } = "";
        }

        private class ExportData
        {
            public string Title { get; set; } = "";
            public string[] Headers { get; set; } = Array.Empty<string>();
            public List<string?[]> Rows { get; set; } = new();
            public string? Error { get; set; }
        }

        // ---------- pages ----------
        public IActionResult Index() => RedirectToAction(nameof(Sales));

        public IActionResult Sales() => View();

        public async Task<IActionResult> Valuation()
        {
            ViewBag.Categories = await _db.Categories.OrderBy(c => c.Name).ToListAsync();
            return View();
        }

        public async Task<IActionResult> Restock()
        {
            ViewBag.Categories = await _db.Categories.OrderBy(c => c.Name).ToListAsync();
            ViewBag.CanReceive = User.IsInRole("Admin") || User.HasClaim("Permission", "Stock.Receive");
            return View();
        }

        // =====================================================================
        // SALES REPORT
        // =====================================================================
        [HttpGet]
        public async Task<IActionResult> SalesSummary([FromQuery] ReportQuery q)
        {
            var range = ReportTime.ParseRange(q.From, q.To, out var error);
            if (range == null) return BadRequest(new { message = error });

            var rows = await LoadSales(range);

            var gross = rows.Sum(x => x.SubTotal);
            var discount = rows.Sum(x => x.Discount);
            var fees = rows.Sum(x => x.DeliveryFee);
            var cost = rows.Sum(x => x.Cost);
            var net = gross - discount;
            var profit = net - cost;

            var cancelled = await _db.Orders.CountAsync(o => o.Status == "Cancelled"
                && o.OrderDate >= range.FromUtc && o.OrderDate < range.ToUtcExclusive);
            var open = await _db.Orders.CountAsync(o => (o.Status == "Pending" || o.Status == "Confirmed")
                && o.OrderDate >= range.FromUtc && o.OrderDate < range.ToUtcExclusive);
            var purchased = await _db.Purchases
                .Where(p => p.PurchaseDate >= range.FromUtc && p.PurchaseDate < range.ToUtcExclusive)
                .SumAsync(p => (decimal?)p.TotalCost) ?? 0m;

            var series = BuildPeriods(rows, NormalizeGroup(q.Group))
                .OrderBy(p => p.Start)
                .Select(p => new { label = p.Label, net = p.Net, profit = p.Profit })
                .ToList();

            var payments = rows.GroupBy(x => x.Payment)
                .Select(g => new { name = g.Key, count = g.Count(), amount = g.Sum(x => x.Total) })
                .OrderByDescending(x => x.amount).ToList();

            var channels = rows.GroupBy(x => x.Channel)
                .Select(g => new { name = g.Key, count = g.Count(), amount = g.Sum(x => x.Total) })
                .OrderByDescending(x => x.amount).ToList();

            return Json(new
            {
                from = range.FromDate.ToString("yyyy-MM-dd"),
                to = range.ToDate.ToString("yyyy-MM-dd"),
                orders = rows.Count,
                gross,
                discount,
                deliveryFees = fees,
                netSales = net,
                cost,
                grossProfit = profit,
                margin = net > 0 ? Math.Round(profit / net * 100, 1) : 0m,
                average = rows.Count > 0 ? Math.Round(net / rows.Count, 2) : 0m,
                purchased,
                cancelled,
                open,
                series,
                payments,
                channels
            });
        }

        [HttpGet]
        public async Task<IActionResult> PeriodsData([FromQuery] ReportQuery q)
        {
            var (rows, error) = await GetPeriods(q);
            if (rows == null) return BadRequest(new { message = error });

            return PageOf(rows, q, p => new
            {
                label = p.Label,
                orders = p.Orders,
                gross = p.Gross,
                discount = p.Discount,
                net = p.Net,
                cost = p.Cost,
                profit = p.Profit,
                margin = p.Margin
            });
        }

        [HttpGet]
        public async Task<IActionResult> StaffData([FromQuery] ReportQuery q)
        {
            var (rows, error) = await GetStaff(q);
            if (rows == null) return BadRequest(new { message = error });

            return PageOf(rows, q, s => new
            {
                name = s.Name,
                orders = s.Orders,
                net = s.Net,
                profit = s.Profit,
                average = s.Average
            });
        }

        [HttpGet]
        public async Task<IActionResult> ProductsData([FromQuery] ReportQuery q)
        {
            var (query, error) = ProductSales(q);
            if (query == null) return BadRequest(new { message = error });

            var size = Math.Clamp(q.Size, 1, 100);
            var total = await query.CountAsync();
            var lastPage = Math.Max(1, (int)Math.Ceiling(total / (double)size));
            var page = Math.Clamp(q.Page, 1, lastPage);

            var rows = await SortProducts(query, q).Skip((page - 1) * size).Take(size).ToListAsync();

            var data = rows.Select(x => new
            {
                name = x.Name,
                quantity = x.Quantity,
                revenue = x.Revenue,
                cost = x.Cost,
                profit = x.Revenue - x.Cost,
                margin = x.Revenue > 0 ? Math.Round((x.Revenue - x.Cost) / x.Revenue * 100, 1) : 0m
            });

            return Json(new { last_page = lastPage, last_row = total, data });
        }

        // =====================================================================
        // STOCK VALUATION
        // =====================================================================
        [HttpGet]
        public async Task<IActionResult> ValuationTotals([FromQuery] ReportQuery q)
        {
            var b = ValuationBase(q);

            return Json(new
            {
                products = await b.CountAsync(),
                units = await b.SumAsync(x => (long?)x.StockQuantity) ?? 0L,
                costValue = await b.SumAsync(x => (decimal?)(x.StockQuantity * x.CostPrice)) ?? 0m,
                retailValue = await b.SumAsync(x => (decimal?)(x.StockQuantity * x.SellPrice)) ?? 0m,
                lowStock = await b.CountAsync(x => x.StockQuantity <= x.ReorderLevel)
            });
        }

        [HttpGet]
        public async Task<IActionResult> ValuationData([FromQuery] ReportQuery q)
        {
            var b = ValuationBase(q);

            var size = Math.Clamp(q.Size, 1, 100);
            var total = await b.CountAsync();
            var lastPage = Math.Max(1, (int)Math.Ceiling(total / (double)size));
            var page = Math.Clamp(q.Page, 1, lastPage);

            var rows = await SortValuation(b, q)
                .Skip((page - 1) * size).Take(size)
                .Select(p => new
                {
                    p.Name,
                    Category = p.Category!.Name,
                    p.StockQuantity,
                    p.Unit,
                    p.CostPrice,
                    p.SellPrice,
                    p.ReorderLevel,
                    p.IsActive
                })
                .ToListAsync();

            var data = rows.Select(p => new
            {
                name = p.Name,
                category = p.Category,
                stock = p.StockQuantity,
                unit = p.Unit,
                costPrice = p.CostPrice,
                sellPrice = p.SellPrice,
                stockValue = p.StockQuantity * p.CostPrice,
                retailValue = p.StockQuantity * p.SellPrice,
                potential = p.StockQuantity * (p.SellPrice - p.CostPrice),
                isLow = p.StockQuantity <= p.ReorderLevel,
                isActive = p.IsActive
            });

            return Json(new { last_page = lastPage, last_row = total, data });
        }

        // =====================================================================
        // SMART RESTOCK
        // =====================================================================
        [HttpGet]
        public async Task<IActionResult> RestockSummary([FromQuery] ReportQuery q)
        {
            var rows = await LoadRestock(q);
            return Json(new
            {
                count = rows.Count,
                urgent = rows.Count(r => r.Urgency == "Urgent"),
                units = rows.Sum(r => r.Suggested),
                estCost = rows.Sum(r => r.EstCost)
            });
        }

        [HttpGet]
        public async Task<IActionResult> RestockData([FromQuery] ReportQuery q)
        {
            var rows = Sorted(await LoadRestock(q), q, RestockKeys, "daysleft", false);

            return PageOf(rows, q, r => new
            {
                name = r.Name,
                category = r.Category,
                stock = r.Stock,
                unit = r.Unit,
                sold30 = r.Sold,
                perDay = r.PerDay,
                daysLeft = r.DaysLeft,
                urgency = r.Urgency,
                suggested = r.Suggested,
                unitCost = r.UnitCost,
                estCost = r.EstCost
            });
        }

        // =====================================================================
        // EXPORTS (Excel and PDF of ALL rows that match the filters)
        // =====================================================================
        [HttpGet]
        public async Task<IActionResult> ExportExcel(string id, [FromQuery] ReportQuery q)
        {
            var d = await LoadExport(id, q);
            if (d == null) return NotFound();
            if (d.Error != null) return BadRequest(d.Error);

            return File(ExportHelper.ToExcel("Report", d.Headers, d.Rows),
                ExportHelper.ExcelContentType, $"{id}-report-{DateTime.Now:yyyyMMdd-HHmm}.xlsx");
        }

        [HttpGet]
        public async Task<IActionResult> ExportPdf(string id, [FromQuery] ReportQuery q)
        {
            var d = await LoadExport(id, q);
            if (d == null) return NotFound();
            if (d.Error != null) return BadRequest(d.Error);

            return File(ExportHelper.ToPdf(d.Title, d.Headers, d.Rows),
                "application/pdf", $"{id}-report-{DateTime.Now:yyyyMMdd-HHmm}.pdf");
        }

        private async Task<ExportData?> LoadExport(string id, ReportQuery q)
        {
            switch ((id ?? "").ToLowerInvariant())
            {
                case "periods":
                    {
                        var (rows, error) = await GetPeriods(q);
                        if (rows == null) return new ExportData { Error = error };
                        return new ExportData
                        {
                            Title = "Sales by " + NormalizeGroup(q.Group) + RangeText(q),
                            Headers = new[] { "Period", "Orders", "Gross sales (Tk)", "Discounts (Tk)", "Delivery fees (Tk)",
                                          "Net sales (Tk)", "Cost of goods (Tk)", "Gross profit (Tk)", "Margin %" },
                            Rows = rows.Select(p => new string?[]
                            {
                            p.Label, p.Orders.ToString(), Money(p.Gross), Money(p.Discount), Money(p.DeliveryFees),
                            Money(p.Net), Money(p.Cost), Money(p.Profit), p.Margin.ToString("0.0", CultureInfo.InvariantCulture)
                            }).ToList()
                        };
                    }

                case "staff":
                    {
                        var (rows, error) = await GetStaff(q);
                        if (rows == null) return new ExportData { Error = error };
                        return new ExportData
                        {
                            Title = "Sales by staff" + RangeText(q),
                            Headers = new[] { "Staff", "Orders", "Net sales (Tk)", "Gross profit (Tk)", "Average sale (Tk)" },
                            Rows = rows.Select(s => new string?[]
                            {
                            s.Name, s.Orders.ToString(), Money(s.Net), Money(s.Profit), Money(s.Average)
                            }).ToList()
                        };
                    }

                case "products":
                    {
                        var (query, error) = ProductSales(q);
                        if (query == null) return new ExportData { Error = error };
                        var rows = await SortProducts(query, q).Take(MaxRows).ToListAsync();
                        return new ExportData
                        {
                            Title = "Sales by product" + RangeText(q),
                            Headers = new[] { "Product", "Qty sold", "Revenue (Tk)", "Cost (Tk)", "Profit (Tk)", "Margin %" },
                            Rows = rows.Select(x => new string?[]
                            {
                            x.Name, x.Quantity.ToString(), Money(x.Revenue), Money(x.Cost), Money(x.Revenue - x.Cost),
                            (x.Revenue > 0 ? Math.Round((x.Revenue - x.Cost) / x.Revenue * 100, 1) : 0m)
                                .ToString("0.0", CultureInfo.InvariantCulture)
                            }).ToList()
                        };
                    }

                case "valuation":
                    {
                        var rows = await SortValuation(ValuationBase(q), q).Take(MaxRows)
                            .Select(p => new
                            {
                                p.Name,
                                Category = p.Category!.Name,
                                p.StockQuantity,
                                p.Unit,
                                p.CostPrice,
                                p.SellPrice,
                                p.IsActive
                            })
                            .ToListAsync();
                        return new ExportData
                        {
                            Title = "Stock valuation",
                            Headers = new[] { "Product", "Category", "In stock", "Unit", "Cost (Tk)", "Price (Tk)",
                                          "Stock value at cost (Tk)", "Stock value at price (Tk)", "Status" },
                            Rows = rows.Select(p => new string?[]
                            {
                            p.Name, p.Category, p.StockQuantity.ToString(), p.Unit, Money(p.CostPrice), Money(p.SellPrice),
                            Money(p.StockQuantity * p.CostPrice), Money(p.StockQuantity * p.SellPrice),
                            p.IsActive ? "Active" : "Inactive"
                            }).ToList()
                        };
                    }

                case "restock":
                    {
                        var rows = Sorted(await LoadRestock(q), q, RestockKeys, "daysleft", false);
                        return new ExportData
                        {
                            Title = "Smart restock suggestions (cover " + Math.Clamp(q.Target, 1, 90) + " days)",
                            Headers = new[] { "Product", "Category", "In stock", "Sold (30 days)", "Per day", "Days left",
                                          "Suggested order", "Unit cost (Tk)", "Estimated cost (Tk)", "Urgency" },
                            Rows = rows.Select(r => new string?[]
                            {
                            r.Name, r.Category, r.Stock.ToString(), r.Sold.ToString(),
                            r.PerDay.ToString("0.00", CultureInfo.InvariantCulture),
                            r.DaysLeft.ToString("0.0", CultureInfo.InvariantCulture),
                            r.Suggested.ToString(), Money(r.UnitCost), Money(r.EstCost), r.Urgency
                            }).ToList()
                        };
                    }

                default:
                    return null;
            }
        }

        // =====================================================================
        // helpers: sales
        // =====================================================================
        // Only COMPLETED orders count as sales. Cancelled orders and open online orders do not.
        private async Task<List<SaleRow>> LoadSales(ReportRange r)
        {
            var orders = await _db.Orders.AsNoTracking()
                .Where(o => o.Status == "Completed" && o.OrderDate >= r.FromUtc && o.OrderDate < r.ToUtcExclusive)
                .OrderBy(o => o.OrderDate)
                .Take(MaxRows)
                .Select(o => new
                {
                    o.Id,
                    o.OrderDate,
                    o.SubTotal,
                    o.Discount,
                    o.DeliveryFee,
                    o.Total,
                    o.Channel,
                    o.PaymentMethod,
                    o.CashierId
                })
                .ToListAsync();

            // Cost of goods per order, summed by the database, using the cost saved at the time of sale
            var costs = await _db.OrderItems.AsNoTracking()
                .Where(i => i.Order!.Status == "Completed"
                         && i.Order.OrderDate >= r.FromUtc && i.Order.OrderDate < r.ToUtcExclusive)
                .GroupBy(i => i.OrderId)
                .Select(g => new { OrderId = g.Key, Cost = g.Sum(x => x.UnitCost * x.Quantity) })
                .ToDictionaryAsync(x => x.OrderId, x => x.Cost);

            return orders.Select(o => new SaleRow
            {
                Id = o.Id,
                Date = ReportTime.ToShopTime(o.OrderDate),
                SubTotal = o.SubTotal,
                Discount = o.Discount,
                DeliveryFee = o.DeliveryFee,
                Total = o.Total,
                Cost = costs.GetValueOrDefault(o.Id),
                Channel = o.Channel,
                Payment = o.PaymentMethod,
                CashierId = o.CashierId
            }).ToList();
        }

        private static string NormalizeGroup(string? g) => (g ?? "").ToLowerInvariant() switch
        {
            "week" => "week",
            "month" => "month",
            _ => "day"
        };

        private static (DateTime Start, string Label) PeriodOf(DateTime d, string group)
        {
            if (group == "month")
            {
                var m = new DateTime(d.Year, d.Month, 1);
                return (m, m.ToString("MMM yyyy", CultureInfo.InvariantCulture));
            }
            if (group == "week")
            {
                var diff = ((int)d.DayOfWeek + 6) % 7;            // weeks start on Monday
                var w = d.Date.AddDays(-diff);
                return (w, "Week of " + w.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            }
            return (d.Date, d.ToString("yyyy-MM-dd ddd", CultureInfo.InvariantCulture));
        }

        private static List<PeriodRow> BuildPeriods(List<SaleRow> rows, string group)
        {
            return rows
                .GroupBy(x => PeriodOf(x.Date, group))
                .Select(g =>
                {
                    var gross = g.Sum(x => x.SubTotal);
                    var disc = g.Sum(x => x.Discount);
                    var net = gross - disc;
                    var cost = g.Sum(x => x.Cost);
                    return new PeriodRow
                    {
                        Start = g.Key.Start,
                        Label = g.Key.Label,
                        Orders = g.Count(),
                        Gross = gross,
                        Discount = disc,
                        DeliveryFees = g.Sum(x => x.DeliveryFee),
                        Net = net,
                        Cost = cost,
                        Profit = net - cost,
                        Margin = net > 0 ? Math.Round((net - cost) / net * 100, 1) : 0m
                    };
                })
                .ToList();
        }

        private async Task<(List<PeriodRow>? Rows, string? Error)> GetPeriods(ReportQuery q)
        {
            var range = ReportTime.ParseRange(q.From, q.To, out var error);
            if (range == null) return (null, error);

            var rows = BuildPeriods(await LoadSales(range), NormalizeGroup(q.Group));
            return (Sorted(rows, q, PeriodKeys, "label", true), null);
        }

        private async Task<(List<StaffRow>? Rows, string? Error)> GetStaff(ReportQuery q)
        {
            var range = ReportTime.ParseRange(q.From, q.To, out var error);
            if (range == null) return (null, error);

            var sales = await LoadSales(range);
            var ids = sales.Where(x => x.CashierId.HasValue).Select(x => x.CashierId!.Value).Distinct().ToList();
            var names = await _db.Users.AsNoTracking()
                .Where(u => ids.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.FullName);

            var rows = sales.GroupBy(x => x.CashierId).Select(g =>
            {
                var net = g.Sum(x => x.SubTotal - x.Discount);
                var cost = g.Sum(x => x.Cost);
                string name;
                if (!g.Key.HasValue) name = "Online orders (no cashier)";
                else name = names.GetValueOrDefault(g.Key.Value) ?? "Unknown user";

                return new StaffRow
                {
                    Name = name,
                    Orders = g.Count(),
                    Net = net,
                    Profit = net - cost,
                    Average = g.Count() > 0 ? Math.Round(net / g.Count(), 2) : 0m
                };
            }).ToList();

            return (Sorted(rows, q, StaffKeys, "net", true), null);
        }

        // Product sales are grouped by the database, so this one is paged in SQL
        private (IQueryable<ProductSalesRow>? Query, string? Error) ProductSales(ReportQuery q)
        {
            var range = ReportTime.ParseRange(q.From, q.To, out var error);
            if (range == null) return (null, error);

            var items = _db.OrderItems.AsNoTracking()
                .Where(i => i.Order!.Status == "Completed"
                         && i.Order.OrderDate >= range.FromUtc && i.Order.OrderDate < range.ToUtcExclusive);

            if (!string.IsNullOrWhiteSpace(q.Search))
            {
                var s = q.Search.Trim().ToLower();
                items = items.Where(i => i.ProductName.ToLower().Contains(s));
            }

            var grouped = items.GroupBy(i => i.ProductId).Select(g => new ProductSalesRow
            {
                ProductId = g.Key,
                Name = g.Max(x => x.ProductName)!,
                Quantity = g.Sum(x => x.Quantity),
                Revenue = g.Sum(x => x.LineTotal),
                Cost = g.Sum(x => x.UnitCost * x.Quantity)
            });

            return (grouped, null);
        }

        private static IOrderedQueryable<ProductSalesRow> SortProducts(IQueryable<ProductSalesRow> src, ReportQuery q)
        {
            var desc = string.IsNullOrEmpty(q.Sort) || string.Equals(q.Dir, "desc", StringComparison.OrdinalIgnoreCase);

            IOrderedQueryable<ProductSalesRow> o = (q.Sort ?? "").ToLowerInvariant() switch
            {
                "name" => desc ? src.OrderByDescending(x => x.Name) : src.OrderBy(x => x.Name),
                "quantity" => desc ? src.OrderByDescending(x => x.Quantity) : src.OrderBy(x => x.Quantity),
                "cost" => desc ? src.OrderByDescending(x => x.Cost) : src.OrderBy(x => x.Cost),
                "profit" => desc ? src.OrderByDescending(x => x.Revenue - x.Cost) : src.OrderBy(x => x.Revenue - x.Cost),
                _ => desc ? src.OrderByDescending(x => x.Revenue) : src.OrderBy(x => x.Revenue)
            };
            return o.ThenBy(x => x.ProductId);
        }

        // =====================================================================
        // helpers: valuation and restock
        // =====================================================================
        private IQueryable<Product> ValuationBase(ReportQuery q)
        {
            var p = _db.Products.AsNoTracking().AsQueryable();

            if (!q.IncludeInactive) p = p.Where(x => x.IsActive);

            if (!string.IsNullOrWhiteSpace(q.Search))
            {
                var s = q.Search.Trim().ToLower();
                p = p.Where(x => x.Name.ToLower().Contains(s) || (x.Barcode != null && x.Barcode.ToLower().Contains(s)));
            }

            if (q.CategoryId.HasValue && q.CategoryId.Value > 0)
            {
                var cat = q.CategoryId.Value;
                p = p.Where(x => x.CategoryId == cat);
            }
            return p;
        }

        private static IOrderedQueryable<Product> SortValuation(IQueryable<Product> src, ReportQuery q)
        {
            var desc = string.Equals(q.Dir, "desc", StringComparison.OrdinalIgnoreCase);

            IOrderedQueryable<Product> o = (q.Sort ?? "").ToLowerInvariant() switch
            {
                "category" => desc ? src.OrderByDescending(x => x.Category!.Name) : src.OrderBy(x => x.Category!.Name),
                "stock" => desc ? src.OrderByDescending(x => x.StockQuantity) : src.OrderBy(x => x.StockQuantity),
                "costprice" => desc ? src.OrderByDescending(x => x.CostPrice) : src.OrderBy(x => x.CostPrice),
                "sellprice" => desc ? src.OrderByDescending(x => x.SellPrice) : src.OrderBy(x => x.SellPrice),
                "stockvalue" => desc ? src.OrderByDescending(x => x.StockQuantity * x.CostPrice) : src.OrderBy(x => x.StockQuantity * x.CostPrice),
                "retailvalue" => desc ? src.OrderByDescending(x => x.StockQuantity * x.SellPrice) : src.OrderBy(x => x.StockQuantity * x.SellPrice),
                "potential" => desc ? src.OrderByDescending(x => x.StockQuantity * (x.SellPrice - x.CostPrice)) : src.OrderBy(x => x.StockQuantity * (x.SellPrice - x.CostPrice)),
                _ => desc ? src.OrderByDescending(x => x.Name) : src.OrderBy(x => x.Name)
            };
            return o.ThenBy(x => x.Id);
        }

        // Rule: demand = units sold in the last 30 days. If that demand over the chosen number of
        // cover days is more than the stock on the shelf, suggest ordering the difference.
        private async Task<List<RestockRow>> LoadRestock(ReportQuery q)
        {
            var target = Math.Clamp(q.Target, 1, 90);
            var since = DateTime.UtcNow.AddDays(-SalesWindowDays);

            var products = _db.Products.AsNoTracking().Where(p => p.IsActive);

            if (!string.IsNullOrWhiteSpace(q.Search))
            {
                var s = q.Search.Trim().ToLower();
                products = products.Where(p => p.Name.ToLower().Contains(s) || (p.Barcode != null && p.Barcode.ToLower().Contains(s)));
            }
            if (q.CategoryId.HasValue && q.CategoryId.Value > 0)
            {
                var cat = q.CategoryId.Value;
                products = products.Where(p => p.CategoryId == cat);
            }

            var raw = await products
                .Select(p => new
                {
                    p.Name,
                    Category = p.Category!.Name,
                    p.StockQuantity,
                    p.Unit,
                    p.CostPrice,
                    Sold = _db.OrderItems
                        .Where(i => i.ProductId == p.Id && i.Order!.Status == "Completed" && i.Order.OrderDate >= since)
                        .Sum(i => (int?)i.Quantity) ?? 0
                })
                .Where(x => x.Sold * target > x.StockQuantity * SalesWindowDays)
                .Take(5000)
                .ToListAsync();

            return raw.Select(x =>
            {
                var daysLeft = Math.Round(x.StockQuantity * (double)SalesWindowDays / x.Sold, 1);
                var suggested = (int)Math.Ceiling(x.Sold * target / (double)SalesWindowDays) - x.StockQuantity;
                return new RestockRow
                {
                    Name = x.Name,
                    Category = x.Category,
                    Stock = x.StockQuantity,
                    Unit = x.Unit,
                    Sold = x.Sold,
                    PerDay = Math.Round(x.Sold / (double)SalesWindowDays, 2),
                    DaysLeft = daysLeft,
                    Suggested = suggested,
                    UnitCost = x.CostPrice,
                    EstCost = suggested * x.CostPrice,
                    Urgency = daysLeft <= 3 ? "Urgent" : daysLeft <= 7 ? "Soon" : "Plan"
                };
            })
            .Where(r => r.Suggested > 0)
            .ToList();
        }

        // =====================================================================
        // helpers: sorting, paging, formatting
        // =====================================================================
        private static readonly Dictionary<string, Func<PeriodRow, object?>> PeriodKeys = new(StringComparer.OrdinalIgnoreCase)
        {
            ["label"] = p => p.Start,
            ["orders"] = p => p.Orders,
            ["gross"] = p => p.Gross,
            ["discount"] = p => p.Discount,
            ["net"] = p => p.Net,
            ["cost"] = p => p.Cost,
            ["profit"] = p => p.Profit,
            ["margin"] = p => p.Margin
        };

        private static readonly Dictionary<string, Func<StaffRow, object?>> StaffKeys = new(StringComparer.OrdinalIgnoreCase)
        {
            ["name"] = s => s.Name,
            ["orders"] = s => s.Orders,
            ["net"] = s => s.Net,
            ["profit"] = s => s.Profit,
            ["average"] = s => s.Average
        };

        private static readonly Dictionary<string, Func<RestockRow, object?>> RestockKeys = new(StringComparer.OrdinalIgnoreCase)
        {
            ["name"] = r => r.Name,
            ["category"] = r => r.Category,
            ["stock"] = r => r.Stock,
            ["sold30"] = r => r.Sold,
            ["perday"] = r => r.PerDay,
            ["daysleft"] = r => r.DaysLeft,
            ["suggested"] = r => r.Suggested,
            ["unitcost"] = r => r.UnitCost,
            ["estcost"] = r => r.EstCost
        };

        private static List<T> Sorted<T>(IEnumerable<T> src, ReportQuery q,
            Dictionary<string, Func<T, object?>> keys, string defaultKey, bool defaultDesc)
        {
            var key = !string.IsNullOrEmpty(q.Sort) && keys.ContainsKey(q.Sort) ? q.Sort : defaultKey;
            var desc = string.IsNullOrEmpty(q.Sort)
                ? defaultDesc
                : string.Equals(q.Dir, "desc", StringComparison.OrdinalIgnoreCase);

            return (desc ? src.OrderByDescending(keys[key]) : src.OrderBy(keys[key])).ToList();
        }

        // Server-side paging of an already sorted list: only one page travels to the browser
        private IActionResult PageOf<T>(List<T> list, ReportQuery q, Func<T, object> shape)
        {
            var size = Math.Clamp(q.Size, 1, 100);
            var total = list.Count;
            var lastPage = Math.Max(1, (int)Math.Ceiling(total / (double)size));
            var page = Math.Clamp(q.Page, 1, lastPage);

            var data = list.Skip((page - 1) * size).Take(size).Select(shape).ToList();
            return Json(new { last_page = lastPage, last_row = total, data });
        }

        private static string Money(decimal v) => v.ToString("N2", CultureInfo.InvariantCulture);

        private static string RangeText(ReportQuery q)
        {
            var r = ReportTime.ParseRange(q.From, q.To, out _);
            return r == null ? "" : $" ({r.FromDate:yyyy-MM-dd} to {r.ToDate:yyyy-MM-dd})";
        }
    }
}