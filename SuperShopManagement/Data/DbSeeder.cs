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
                ("Customer", "Registered customer")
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
                ("Sales.Process",  "Confirm and complete online orders", "Sales")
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

            SeedCatalog(db);
            SeedSuppliers(db);

            // 7. Starter users
            EnsureUser(db, "admin", "System Admin", "admin@supershop.com", "Admin", "Admin@123");
            EnsureUser(db, "manager", "Test Manager", "manager@supershop.com", "Manager", "Manager@123");
            EnsureUser(db, "cashier", "Test Cashier", "cashier@supershop.com", "Cashier", "Cashier@123");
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