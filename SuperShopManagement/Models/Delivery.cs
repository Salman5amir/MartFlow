using System.ComponentModel.DataAnnotations;

namespace SuperShopManagement.Models
{
    // One delivery per online order
    public class Delivery
    {
        public int Id { get; set; }

        public int OrderId { get; set; }
        public Order? Order { get; set; }

        public int? RiderId { get; set; }
        public User? Rider { get; set; }

        [Required, MaxLength(30)]
        public string Status { get; set; } = "Packed";   // Packed, Out for delivery, Delivered

        public double? Latitude { get; set; }
        public double? Longitude { get; set; }

        [MaxLength(200)]
        public string? Note { get; set; }

        public DateTime PackedAt { get; set; } = DateTime.UtcNow;
        public DateTime? OutForDeliveryAt { get; set; }
        public DateTime? DeliveredAt { get; set; }
    }
}