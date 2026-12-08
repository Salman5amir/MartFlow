using Microsoft.AspNetCore.Identity;
using SuperShopManagement.Models;

namespace SuperShopManagement.Data
{
    public static class DbSeeder
    {
        public static void Seed(AppDbContext db)
        {
            // 1. Company
            if (!db.Companies.Any())
            {
                db.Companies.Add(new Company
                {
                    Name = "MartFlow Ltd.",
                    Address = "Chattogram, Bangladesh",
                    Phone = "01700000000",
                    Email = "info@supershop.com"
                });
                db.SaveChanges();
            }

            // 2. Roles
            var roles = new[]
            {
                ("Admin",    "Full access to everything"),
                ("Manager",  "Manages products, stock and staff"),
                ("Cashier",  "Handles sales at the counter"),
                ("Staff",    "General shop staff"),
                ("Customer", "Registered customer"),
                ("Rider",    "Delivers online orders")
            };
            foreach (var (name, desc) in roles)
            {
                if (!db.UserRoles.Any(r => r.RoleName == name))
                    db.UserRoles.Add(new UserRole { RoleName = name, Description = desc });
            }
            db.SaveChanges();

            // 3. Permissions
            var perms = new[]
            {
                ("Dashboard.View", "View dashboard",       "General"),
                ("Admin.Access",   "Open admin panel",     "Administration"),
                ("Users.View",     "View users",           "Users"),
                ("Users.Manage",   "Create and edit users","Users"),
                ("Roles.View",     "View roles",           "Roles"),
                ("Roles.Manage",   "Create roles and set permissions", "Roles"),
                ("Menu.View",      "View menu items",      "Menu"),
                ("Menu.Manage",    "Add and edit menu items", "Menu"),
                ("Products.View",  "View products and categories", "Products"),
                ("Products.Manage","Create and edit products and categories", "Products"),
                ("Sales.Create",   "Use the POS counter",          "Sales"),
                ("Sales.View",     "View orders and invoices",     "Sales"),
                ("Sales.ViewAll",  "See orders of all cashiers",   "Sales"),
				("Sales.Cancel",   "Cancel a completed sale",      "Sales"),
                ("Company.Manage", "Edit company settings",        "Administration"),
                ("Stock.View",     "View suppliers and purchases", "Stock"),
                ("Stock.Receive",  "Receive stock from suppliers", "Stock"),
                ("Stock.Manage",   "Create and edit suppliers",    "Stock"),
                ("Sales.Process",  "Confirm and complete online orders", "Sales"),
                ("Delivery.View",   "View the deliveries list",           "Delivery"),
                ("Delivery.Manage", "Pack orders and assign riders",      "Delivery"),
                ("Delivery.Rider",  "Use the rider screen",               "Delivery")
            };
            foreach (var (code, name, group) in perms)
            {
                if (!db.Permissions.Any(p => p.Code == code))
                    db.Permissions.Add(new Permission { Code = code, Name = name, GroupName = group });
            }
            db.SaveChanges();

            // 4. First-time role -> permission links
            if (!db.RolePermissions.Any())
            {
                var dash = db.Permissions.First(p => p.Code == "Dashboard.View");
                var adminAccess = db.Permissions.First(p => p.Code == "Admin.Access");

                foreach (var role in db.UserRoles.ToList())
                {
                    db.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = dash.Id });
                    if (role.RoleName == "Admin")
                        db.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = adminAccess.Id });
                }
                db.SaveChanges();
            }

            // 5. Extra links added later (safe to run many times)
            EnsureGrant(db, "Admin", "Users.View");
            EnsureGrant(db, "Admin", "Users.Manage");
            EnsureGrant(db, "Manager", "Users.View");
            EnsureGrant(db, "Admin", "Roles.View");
            EnsureGrant(db, "Admin", "Roles.Manage");
            EnsureGrant(db, "Admin", "Menu.View");
            EnsureGrant(db, "Admin", "Menu.Manage");
			EnsureGrant(db, "Admin", "Company.Manage");

            foreach (var code in new[] { "Stock.View", "Stock.Receive", "Stock.Manage" })
            {
                EnsureGrant(db, "Admin", code);
                EnsureGrant(db, "Manager", code);
            }
            EnsureGrant(db, "Admin", "Sales.Process");
            EnsureGrant(db, "Manager", "Sales.Process");
            EnsureGrant(db, "Admin", "Products.View");
            EnsureGrant(db, "Admin", "Products.Manage");
            EnsureGrant(db, "Manager", "Products.View");
            EnsureGrant(db, "Manager", "Products.Manage");
            EnsureGrant(db, "Cashier", "Products.View");

            foreach (var code in new[] { "Sales.Create", "Sales.View", "Sales.ViewAll", "Sales.Cancel" })
            {
                EnsureGrant(db, "Admin", code);
                EnsureGrant(db, "Manager", code);
            }
            EnsureGrant(db, "Cashier", "Sales.Create");
            EnsureGrant(db, "Cashier", "Sales.View");   // a cashier sees only their own sales

            foreach (var code in new[] { "Delivery.View", "Delivery.Manage" })
            {
                EnsureGrant(db, "Admin", code);
                EnsureGrant(db, "Manager", code);
            }
            EnsureGrant(db, "Rider", "Delivery.Rider");
            EnsureGrant(db, "Rider", "Dashboard.View");
            // 6. Sidebar menu
            if (!db.MenuItems.Any())
            {
                db.MenuItems.AddRange(
                    new MenuItem { Title = "Dashboard", Icon = "bi-speedometer2", Controller = "Home", Action = "Index", PermissionCode = "Dashboard.View", SortOrder = 1 },
                    new MenuItem { Title = "Admin Panel", Icon = "bi-shield-lock", Controller = "Admin", Action = "Index", PermissionCode = "Admin.Access", SortOrder = 99 }
                );
                db.SaveChanges();
            }
            EnsureMenu(db, "Users", "bi-people", "Users", "Index", "Users.View", 2);
            EnsureMenu(db, "Roles", "bi-shield-check", "Roles", "Index", "Roles.View", 3);
            EnsureMenu(db, "Menu Manager", "bi-list-ul", "Menu", "Index", "Menu.View", 4);
            EnsureMenu(db, "Products", "bi-box-seam", "Products", "Index", "Products.View", 5);
            EnsureMenu(db, "Categories", "bi-tags", "Categories", "Index", "Products.View", 6);
            EnsureMenu(db, "POS", "bi-cart4", "Pos", "Index", "Sales.Create", 7);
            EnsureMenu(db, "Orders", "bi-receipt", "Orders", "Index", "Sales.View", 8);
			EnsureMenu(db, "Company Settings", "bi-building-gear", "Company", "Index", "Company.Manage", 90);
            EnsureMenu(db, "Receive Stock", "bi-box-arrow-in-down", "Purchases", "Create", "Stock.Receive", 9);
            EnsureMenu(db, "Purchases", "bi-truck", "Purchases", "Index", "Stock.View", 10);
            EnsureMenu(db, "Suppliers", "bi-person-lines-fill", "Suppliers", "Index", "Stock.View", 11);
            EnsureMenu(db, "Deliveries", "bi-geo-alt", "Deliveries", "Index", "Delivery.View", 12);
            EnsureMenu(db, "My Deliveries", "bi-bicycle", "Rider", "Index", "Delivery.Rider", 13);

            SeedCatalog(db);
            SeedSuppliers(db);
            ApplyMenuGroups(db);
            ApplyCategoryIcons(db);
            ReportSeeder.Seed(db);

            // 7. Starter users
            EnsureUser(db, "admin", "System Admin", "admin@supershop.com", "Admin", "Admin@123");
            EnsureUser(db, "manager", "Test Manager", "manager@supershop.com", "Manager", "Manager@123");
            EnsureUser(db, "cashier", "Test Cashier", "cashier@supershop.com", "Cashier", "Cashier@123");
            EnsureUser(db, "rider", "Test Rider", "rider@supershop.com", "Rider", "Rider@123");
        }

        // Sample categories and 24 products so the list and pagination can be demonstrated.
        // Runs only when the tables are empty.
        private static void SeedCatalog(AppDbContext db)
        {
            if (!db.Categories.Any())
            {
                db.Categories.AddRange(
                    new Category { Name = "Grocery" },
                    new Category { Name = "Beverages" },
                    new Category { Name = "Snacks" },
                    new Category { Name = "Household" },
                    new Category { Name = "Personal Care" });
                db.SaveChanges();
            }

            if (!db.Products.Any())
            {
                var cats = db.Categories.OrderBy(c => c.Id).ToList();
                var names = new[]
                {
                    "Basmati Rice 1kg", "Soybean Oil 1L", "Sugar 1kg", "Salt 1kg", "Red Lentil 500g",
                    "Milk Powder 400g", "Tea Leaves 200g", "Mineral Water 1.5L", "Orange Juice 1L", "Cola 500ml",
                    "Potato Chips", "Chocolate Bar", "Biscuits Pack", "Instant Noodles", "Dish Soap",
                    "Laundry Detergent", "Toilet Paper 4pk", "Floor Cleaner", "Toothpaste", "Shampoo 200ml",
                    "Bath Soap", "Hand Wash", "Eggs 12pcs", "Bread Loaf"
                };

                for (var i = 1; i <= names.Length; i++)
                {
                    var cost = 20 + i * 7;
                    db.Products.Add(new Product
                    {
                        Name = names[i - 1],
                        Barcode = "8901000" + (1000 + i),
                        CategoryId = cats[((i - 1) / 5) % cats.Count].Id,
                        Unit = "pcs",
                        CostPrice = cost,
                        SellPrice = Math.Round(cost * 1.2m, 0),
                        StockQuantity = i % 6 == 0 ? 3 : 20 + i * 3,   // every 6th item is low stock
                        ReorderLevel = 10
                    });
                }
                db.SaveChanges();
            }
        }
        // Two sample suppliers so the screens have something to pick (only when the table is empty)
        private static void SeedSuppliers(AppDbContext db)
        {
            if (db.Suppliers.Any()) return;

            db.Suppliers.AddRange(
                new Supplier { Name = "Fresh Foods Wholesale", ContactPerson = "Rahim Uddin", Phone = "01711111111", Address = "Chattogram" },
                new Supplier { Name = "City Distributors Ltd.", ContactPerson = "Karim Hossain", Phone = "01822222222", Address = "Dhaka" });
            db.SaveChanges();
        }

        // Groups, a clean sort order and hover text for the built-in menu items.
        // Only items still in the default "General" group are touched, so later edits
        // made in Menu Manager are never overwritten.
        private static void ApplyMenuGroups(AppDbContext db)
        {
            var map = new Dictionary<string, (string Group, int Sort, string Tip)>(StringComparer.OrdinalIgnoreCase)
            {
                ["Home/Index"] = ("Main", 1, "Your dashboard and the permissions you have."),
                ["Pos/Index"] = ("Sales", 10, "Sell at the counter: scan or search products, take payment, print an invoice."),
                ["Orders/Index"] = ("Sales", 11, "Review counter and online orders. Confirm, complete or cancel them."),
                ["Products/Index"] = ("Inventory", 20, "Products, prices, stock levels and photos."),
                ["Categories/Index"] = ("Inventory", 21, "Group products into categories with icons."),
                ["Purchases/Create"] = ("Inventory", 22, "Record goods received from a supplier. Stock goes up."),
                ["Purchases/Index"] = ("Inventory", 23, "History of goods received, with printable receipts."),
                ["Suppliers/Index"] = ("Inventory", 24, "Supplier contact details."),
                ["Users/Index"] = ("Administration", 30, "Staff and customer accounts and their roles."),
                ["Roles/Index"] = ("Administration", 31, "Create roles and choose what each role can do."),
                ["Menu/Index"] = ("Administration", 32, "Choose which links appear in this sidebar."),
                ["Company/Index"] = ("Administration", 33, "Company name, contact details and logo."),
                ["Deliveries/Index"] = ("Delivery", 12, "Pack online orders, assign riders and follow every delivery."),
                ["Rider/Index"] = ("Delivery", 13, "Your assigned deliveries: start a trip and mark it delivered."),
                ["Admin/Index"] = ("Administration", 34, "Administrator panel.")
            };

            var changed = false;
            foreach (var m in db.MenuItems.Where(x => x.GroupName == "General").ToList())
            {
                if (!map.TryGetValue(m.Controller + "/" + m.Action, out var info)) continue;
                m.GroupName = info.Group;
                m.SortOrder = info.Sort;
                m.Description ??= info.Tip;
                changed = true;
            }
            if (changed) db.SaveChanges();
        }

        // Icons for the sample categories (only while they still have the default icon)
        private static void ApplyCategoryIcons(AppDbContext db)
        {
            var icons = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Grocery"] = "bi-basket3",
                ["Beverages"] = "bi-cup-straw",
                ["Snacks"] = "bi-cookie",
                ["Household"] = "bi-house-heart",
                ["Personal Care"] = "bi-heart-pulse"
            };

            var changed = false;
            foreach (var c in db.Categories.Where(x => x.Icon == "bi-tag").ToList())
            {
                if (icons.TryGetValue(c.Name, out var icon)) { c.Icon = icon; changed = true; }
            }
            if (changed) db.SaveChanges();
        }
        private static void EnsureGrant(AppDbContext db, string roleName, string permissionCode)
        {
            var role = db.UserRoles.FirstOrDefault(r => r.RoleName == roleName);
            var perm = db.Permissions.FirstOrDefault(p => p.Code == permissionCode);
            if (role == null || perm == null) return;

            if (!db.RolePermissions.Any(rp => rp.RoleId == role.Id && rp.PermissionId == perm.Id))
            {
                db.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = perm.Id });
                db.SaveChanges();
            }
        }

        private static void EnsureMenu(AppDbContext db, string title, string icon, string controller,
                                       string action, string permissionCode, int sortOrder)
        {
            if (db.MenuItems.Any(m => m.Controller == controller && m.Action == action)) return;

            db.MenuItems.Add(new MenuItem
            {
                Title = title,
                Icon = icon,
                Controller = controller,
                Action = action,
                PermissionCode = permissionCode,
                SortOrder = sortOrder
            });
            db.SaveChanges();
        }

        // Hosting: replace the well-known demo passwords with ones set in the host's settings.
        // Only accounts that still have the default password are changed.
        public static void ApplyConfiguredPasswords(AppDbContext db, IConfiguration config)
        {
            var defaults = new[]
            {
                ("admin", "Admin@123", "Seed:AdminPassword"),
                ("manager", "Manager@123", "Seed:ManagerPassword"),
                ("cashier", "Cashier@123", "Seed:CashierPassword"),
                ("rider", "Rider@123", "Seed:RiderPassword")
            };

            var hasher = new PasswordHasher<User>();
            foreach (var (username, defaultPassword, key) in defaults)
            {
                var newPassword = config[key];
                if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 8) continue;

                var user = db.Users.FirstOrDefault(u => u.Username == username);
                if (user == null) continue;
                if (hasher.VerifyHashedPassword(user, user.PasswordHash, defaultPassword) == PasswordVerificationResult.Failed) continue;

                user.PasswordHash = hasher.HashPassword(user, newPassword);
                db.SaveChanges();
            }
        }
        private static void EnsureUser(AppDbContext db, string username, string fullName,
                                       string email, string roleName, string password)
        {
            if (db.Users.Any(u => u.Username == username)) return;

            var user = new User
            {
                FullName = fullName,
                Username = username,
                Email = email,
                CompanyId = db.Companies.First().Id,
                UserRoleId = db.UserRoles.First(r => r.RoleName == roleName).Id
            };
            user.PasswordHash = new PasswordHasher<User>().HashPassword(user, password);

            db.Users.Add(user);
            db.SaveChanges();
        }
    }
}