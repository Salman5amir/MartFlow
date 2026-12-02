using SuperShopManagement.Models;

namespace SuperShopManagement.Data
{
    // Adds the reports permission and sidebar links. Safe to run on every start.
    public static class ReportSeeder
    {
        public static void Seed(AppDbContext db)
        {
            if (!db.Permissions.Any(p => p.Code == "Reports.View"))
            {
                db.Permissions.Add(new Permission
                {
                    Code = "Reports.View",
                    Name = "View business reports",
                    GroupName = "Reports"
                });
                db.SaveChanges();
            }

            var perm = db.Permissions.First(p => p.Code == "Reports.View");
            foreach (var roleName in new[] { "Admin", "Manager" })
            {
                var role = db.UserRoles.FirstOrDefault(r => r.RoleName == roleName);
                if (role != null && !db.RolePermissions.Any(rp => rp.RoleId == role.Id && rp.PermissionId == perm.Id))
                {
                    db.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = perm.Id });
                    db.SaveChanges();
                }
            }

            AddMenu(db, "Sales Report", "bi-graph-up-arrow", "Sales", 25,
                "Daily, weekly and monthly sales, profit, top products and staff performance.");
            AddMenu(db, "Stock Valuation", "bi-currency-exchange", "Valuation", 26,
                "How much money is tied up in stock, at cost and at selling price.");
            AddMenu(db, "Smart Restock", "bi-lightbulb", "Restock", 27,
                "Suggests what to reorder, based on the last 30 days of sales.");
        }

        private static void AddMenu(AppDbContext db, string title, string icon, string action, int sort, string tip)
        {
            if (db.MenuItems.Any(m => m.Controller == "Reports" && m.Action == action)) return;

            db.MenuItems.Add(new MenuItem
            {
                Title = title,
                Icon = icon,
                Controller = "Reports",
                Action = action,
                PermissionCode = "Reports.View",
                SortOrder = sort,
                GroupName = "Reports",
                Description = tip
            });
            db.SaveChanges();
        }
    }
}