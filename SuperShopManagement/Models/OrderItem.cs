using System.ComponentModel.DataAnnotations;

namespace SuperShopManagement.Models
{
    public class OrderItem
    {
        public int Id { get; set; }

        public int OrderId { get; set; }
        public Order? Order { get; set; }

        public int ProductId { get; set; }
        public Product? Product { get; set; }

        // Copied at the time of sale, so old invoices never change when prices change later
        [Required, MaxLength(150)]
        public string ProductName { get; set; } = string.Empty;

        public decimal UnitPrice { get; set; }
        public decimal UnitCost { get; set; }      // used for profit reports later
        public int Quantity { get; set; }
        public decimal LineTotal { get; set; }
    }
}