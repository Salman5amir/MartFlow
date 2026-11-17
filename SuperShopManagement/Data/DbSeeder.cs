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
                    Name = "Super Shop Ltd.",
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
                ("Dashboard.View", "View dashboard",   "General"),
                ("Admin.Access",   "Open admin panel", "Administration")
            };
            foreach (var (code, name, group) in perms)
            {
                if (!db.Permissions.Any(p => p.Code == code))
                    db.Permissions.Add(new Permission { Code = code, Name = name, GroupName = group });
            }
            db.SaveChanges();

            // 4. Role -> permission (only the first time, so later edits are never overwritten)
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

            // 5. Sidebar menu
            if (!db.MenuItems.Any())
            {
                db.MenuItems.AddRange(
                    new MenuItem { Title = "Dashboard", Icon = "bi-speedometer2", Controller = "Home", Action = "Index", PermissionCode = "Dashboard.View", SortOrder = 1 },
                    new MenuItem { Title = "Admin Panel", Icon = "bi-shield-lock", Controller = "Admin", Action = "Index", PermissionCode = "Admin.Access", SortOrder = 99 }
                );
                db.SaveChanges();
            }

            // 6. Starter users (change these passwords before any real use)
            EnsureUser(db, "admin", "System Admin", "admin@supershop.com", "Admin", "Admin@123");
            EnsureUser(db, "manager", "Test Manager", "manager@supershop.com", "Manager", "Manager@123");
            EnsureUser(db, "cashier", "Test Cashier", "cashier@supershop.com", "Cashier", "Cashier@123");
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