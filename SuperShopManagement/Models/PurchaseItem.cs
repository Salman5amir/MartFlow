using System.ComponentModel.DataAnnotations;

namespace SuperShopManagement.Models
{
    public class PurchaseItem
    {
        public int Id { get; set; }

        public int PurchaseId { get; set; }
        public Purchase? Purchase { get; set; }

        public int ProductId { get; set; }
        public Product? Product { get; set; }

        // Copied at the time of purchase
        [Required, MaxLength(150)]
        public string ProductName { get; set; } = string.Empty;

        public int Quantity { get; set; }
        public decimal UnitCost { get; set; }
        public decimal LineTotal { get; set; }
    }
}