using System.ComponentModel.DataAnnotations;

namespace SuperShopManagement.Models
{
    public class Purchase
    {
        public int Id { get; set; }

        [Required, MaxLength(30)]
        public string ReferenceNo { get; set; } = string.Empty;

        public DateTime PurchaseDate { get; set; } = DateTime.UtcNow;

        public int SupplierId { get; set; }
        public Supplier? Supplier { get; set; }

        [MaxLength(50)]
        public string? SupplierInvoiceNo { get; set; }

        public decimal TotalCost { get; set; }

        [MaxLength(300)]
        public string? Notes { get; set; }

        public int? ReceivedById { get; set; }
        public User? ReceivedBy { get; set; }

        public ICollection<PurchaseItem> Items { get; set; } = new List<PurchaseItem>();
    }
}