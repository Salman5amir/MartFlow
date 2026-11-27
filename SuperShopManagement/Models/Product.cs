using System.ComponentModel.DataAnnotations;

namespace SuperShopManagement.Models
{
    public class Product
    {
        public int Id { get; set; }

        [Required, MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(50)]
        public string? Barcode { get; set; }

        [MaxLength(20)]
        public string Unit { get; set; } = "pcs";

        public decimal CostPrice { get; set; }
        public decimal SellPrice { get; set; }

        public int StockQuantity { get; set; }
        public int ReorderLevel { get; set; } = 10;

        [MaxLength(255)]
        public string? ImageUrl { get; set; }

        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public int CategoryId { get; set; }
        public Category? Category { get; set; }
    }
}