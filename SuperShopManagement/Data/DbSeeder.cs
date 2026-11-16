using Microsoft.AspNetCore.Identity;
using SuperShopManagement.Models;

namespace SuperShopManagement.Data
{
    public static class DbSeeder
    {
        public static void Seed(AppDbContext db)
        {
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

            if (!db.UserRoles.Any())
            {
                db.UserRoles.AddRange(
                    new UserRole { RoleName = "Admin", Description = "Full access" },
                    new UserRole { RoleName = "Manager", Description = "Manage products and staff" },
                    new UserRole { RoleName = "Cashier", Description = "Sales only" }
                );
                db.SaveChanges();
            }

            if (!db.Users.Any())
            {
                var company = db.Companies.First();
                var adminRole = db.UserRoles.First(r => r.RoleName == "Admin");

                var admin = new User
                {
                    FullName = "System Admin",
                    Username = "admin",
                    Email = "admin@supershop.com",
                    CompanyId = company.Id,
                    UserRoleId = adminRole.Id
                };

                var hasher = new PasswordHasher<User>();
                admin.PasswordHash = hasher.HashPassword(admin, "Admin@123");

                db.Users.Add(admin);
                db.SaveChanges();
            }
        }
    }
}