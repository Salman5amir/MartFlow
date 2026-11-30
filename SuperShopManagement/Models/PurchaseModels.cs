using System.ComponentModel.DataAnnotations;

namespace SuperShopManagement.Models
{
    // Sent by the "Receive stock" screen
    public class PurchaseRequest
    {
        public int SupplierId { get; set; }
        public string? SupplierInvoiceNo { get; set; }
        public string? Notes { get; set; }
        public List<PurchaseLineRequest> Items { get; set; } = new();
    }

    public class PurchaseLineRequest
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
        public decimal UnitCost { get; set; }
    }

    public class SupplierFormViewModel
    {
        public int Id { get; set; }

        [Required, MaxLength(120), Display(Name = "Supplier name")]
        public string Name { get; set; } = string.Empty;

        [MaxLength(100), Display(Name = "Contact person")]
        public string? ContactPerson { get; set; }

        [Phone, MaxLength(20)]
        public string? Phone { get; set; }

        [EmailAddress, MaxLength(100)]
        public string? Email { get; set; }

        [MaxLength(250)]
        public string? Address { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;
    }
}