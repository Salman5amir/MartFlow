using System.ComponentModel.DataAnnotations;

namespace SuperShopManagement.Models
{
    public class Order
    {
        public int Id { get; set; }

        [Required, MaxLength(30)]
        public string InvoiceNo { get; set; } = string.Empty;

        public DateTime OrderDate { get; set; } = DateTime.UtcNow;

        [Required, MaxLength(20)]
        public string Channel { get; set; } = "POS";          // POS now, Online later

        [Required, MaxLength(20)]
        public string Status { get; set; } = "Completed";     // Completed, Cancelled

        [MaxLength(100)]
        public string? CustomerName { get; set; }

        [MaxLength(20)]
        public string? CustomerPhone { get; set; }

        public decimal SubTotal { get; set; }
        public decimal Discount { get; set; }
        public decimal Total { get; set; }
        public decimal PaidAmount { get; set; }

        [Required, MaxLength(30)]
        public string PaymentMethod { get; set; } = "Cash";

        [MaxLength(300)]
        public string? Notes { get; set; }

        public int? CashierId { get; set; }
        public User? Cashier { get; set; }

        public DateTime? CancelledAt { get; set; }

        [MaxLength(200)]
        public string? CancelReason { get; set; }

        // ----- online orders -----
        public int? CustomerId { get; set; }
        public User? Customer { get; set; }

        [MaxLength(300)]
        public string? DeliveryAddress { get; set; }

        public decimal DeliveryFee { get; set; }

        public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    }
}