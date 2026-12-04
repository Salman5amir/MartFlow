namespace SuperShopManagement.Models
{
    public class PackViewModel
    {
        public int? SelectedOrderId { get; set; }
        public List<ReadyOrder> Orders { get; set; } = new();
        public List<RiderOption> Riders { get; set; } = new();
    }

    public class ReadyOrder
    {
        public int Id { get; set; }
        public string InvoiceNo { get; set; } = string.Empty;
        public string? Customer { get; set; }
        public string? Phone { get; set; }
        public string? Address { get; set; }
        public decimal Total { get; set; }
    }

    public class RiderOption
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }
}