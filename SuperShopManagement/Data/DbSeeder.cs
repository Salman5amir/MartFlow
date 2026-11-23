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
                ("Dashboard.View", "View dashboard",       "General"),
                ("Admin.Access",   "Open admin panel",     "Administration"),
                ("Users.View",     "View users",           "Users"),
                ("Users.Manage",   "Create and edit users","Users"),
                ("Roles.View",     "View roles",           "Roles"),
                ("Roles.Manage",   "Create roles and set permissions", "Roles"),
                ("Menu.View",      "View menu items",      "Menu"),
                ("Menu.Manage",    "Add and edit menu items", "Menu")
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

            // 7. Starter users
            EnsureUser(db, "admin", "System Admin", "admin@supershop.com", "Admin", "Admin@123");
            EnsureUser(db, "manager", "Test Manager", "manager@supershop.com", "Manager", "Manager@123");
            EnsureUser(db, "cashier", "Test Cashier", "cashier@supershop.com", "Cashier", "Cashier@123");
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