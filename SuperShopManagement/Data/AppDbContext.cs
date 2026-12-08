using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SuperShopManagement.Models;

namespace SuperShopManagement.Data
{
    public class AppDbContext : DbContext, IDataProtectionKeyContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Company> Companies { get; set; }
        public DbSet<UserRole> UserRoles { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Permission> Permissions { get; set; }
        public DbSet<RolePermission> RolePermissions { get; set; }
        public DbSet<MenuItem> MenuItems { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<Supplier> Suppliers { get; set; }
        public DbSet<Purchase> Purchases { get; set; }
        public DbSet<PurchaseItem> PurchaseItems { get; set; }
        public DbSet<Delivery> Deliveries { get; set; }

        public DbSet<DataProtectionKey> DataProtectionKeys { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>().HasIndex(u => u.Username).IsUnique();

            modelBuilder.Entity<User>()
                .HasOne(u => u.Company).WithMany(c => c.Users)
                .HasForeignKey(u => u.CompanyId).OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<User>()
                .HasOne(u => u.UserRole).WithMany(r => r.Users)
                .HasForeignKey(u => u.UserRoleId).OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<UserRole>().HasIndex(r => r.RoleName).IsUnique();
            modelBuilder.Entity<Permission>().HasIndex(p => p.Code).IsUnique();

            modelBuilder.Entity<RolePermission>()
                .HasKey(rp => new { rp.RoleId, rp.PermissionId });

            modelBuilder.Entity<RolePermission>()
                .HasOne(rp => rp.Role).WithMany(r => r.RolePermissions)
                .HasForeignKey(rp => rp.RoleId).OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<RolePermission>()
                .HasOne(rp => rp.Permission).WithMany(p => p.RolePermissions)
                .HasForeignKey(rp => rp.PermissionId).OnDelete(DeleteBehavior.Cascade);

            // ---------- Products ----------
            modelBuilder.Entity<Category>().HasIndex(c => c.Name).IsUnique();

            modelBuilder.Entity<Product>().HasIndex(p => p.Barcode).IsUnique();
            modelBuilder.Entity<Product>().Property(p => p.CostPrice).HasPrecision(18, 2);
            modelBuilder.Entity<Product>().Property(p => p.SellPrice).HasPrecision(18, 2);

            modelBuilder.Entity<Product>()
                .HasOne(p => p.Category).WithMany(c => c.Products)
                .HasForeignKey(p => p.CategoryId).OnDelete(DeleteBehavior.Restrict);

            // ---------- Orders ----------
            modelBuilder.Entity<Order>().HasIndex(o => o.InvoiceNo).IsUnique();
            modelBuilder.Entity<Order>().HasIndex(o => o.OrderDate);

            modelBuilder.Entity<Order>().Property(o => o.SubTotal).HasPrecision(18, 2);
            modelBuilder.Entity<Order>().Property(o => o.Discount).HasPrecision(18, 2);
            modelBuilder.Entity<Order>().Property(o => o.Total).HasPrecision(18, 2);
            modelBuilder.Entity<Order>().Property(o => o.PaidAmount).HasPrecision(18, 2);
            modelBuilder.Entity<Order>().Property(o => o.DeliveryFee).HasPrecision(18, 2);

            modelBuilder.Entity<Order>()
                .HasOne(o => o.Customer).WithMany()
                .HasForeignKey(o => o.CustomerId).OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Order>()
                .HasOne(o => o.Cashier).WithMany()
                .HasForeignKey(o => o.CashierId).OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<OrderItem>().Property(i => i.UnitPrice).HasPrecision(18, 2);
            modelBuilder.Entity<OrderItem>().Property(i => i.UnitCost).HasPrecision(18, 2);
            modelBuilder.Entity<OrderItem>().Property(i => i.LineTotal).HasPrecision(18, 2);

            modelBuilder.Entity<OrderItem>()
                .HasOne(i => i.Order).WithMany(o => o.Items)
                .HasForeignKey(i => i.OrderId).OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<OrderItem>()
                .HasOne(i => i.Product).WithMany()
                .HasForeignKey(i => i.ProductId).OnDelete(DeleteBehavior.Restrict);

            // ---------- Suppliers and purchases ----------
            modelBuilder.Entity<Supplier>().HasIndex(s => s.Name).IsUnique();

            modelBuilder.Entity<Purchase>().HasIndex(p => p.ReferenceNo).IsUnique();
            modelBuilder.Entity<Purchase>().HasIndex(p => p.PurchaseDate);
            modelBuilder.Entity<Purchase>().Property(p => p.TotalCost).HasPrecision(18, 2);

            modelBuilder.Entity<Purchase>()
                .HasOne(p => p.Supplier).WithMany(s => s.Purchases)
                .HasForeignKey(p => p.SupplierId).OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Purchase>()
                .HasOne(p => p.ReceivedBy).WithMany()
                .HasForeignKey(p => p.ReceivedById).OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<PurchaseItem>().Property(i => i.UnitCost).HasPrecision(18, 2);
            modelBuilder.Entity<PurchaseItem>().Property(i => i.LineTotal).HasPrecision(18, 2);

            modelBuilder.Entity<PurchaseItem>()
                .HasOne(i => i.Purchase).WithMany(p => p.Items)
                .HasForeignKey(i => i.PurchaseId).OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<PurchaseItem>()
                .HasOne(i => i.Product).WithMany()
                .HasForeignKey(i => i.ProductId).OnDelete(DeleteBehavior.Restrict);
            // ---------- Deliveries ----------
            modelBuilder.Entity<Delivery>().HasIndex(d => d.OrderId).IsUnique();
            modelBuilder.Entity<Delivery>().HasIndex(d => d.Status);

            modelBuilder.Entity<Delivery>()
                .HasOne(d => d.Order).WithMany()
                .HasForeignKey(d => d.OrderId).OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Delivery>()
                .HasOne(d => d.Rider).WithMany()
                .HasForeignKey(d => d.RiderId).OnDelete(DeleteBehavior.Restrict);
            // Defaults so existing rows get a sensible value when the columns are added
            modelBuilder.Entity<MenuItem>().Property(m => m.GroupName).HasDefaultValue("General");
            modelBuilder.Entity<Category>().Property(c => c.Icon).HasDefaultValue("bi-tag");
        }
    }
}