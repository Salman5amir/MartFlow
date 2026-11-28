namespace SuperShopManagement.Models
{
    // What the counter screen sends to the server. Prices are NOT sent:
    // the server reads prices from the database, so nobody can edit a price in the browser.
    public class CheckoutRequest
    {
        public List<CheckoutItem> Items { get; set; } = new();
        public decimal Discount { get; set; }
        public string PaymentMethod { get; set; } = "Cash";
        public decimal PaidAmount { get; set; }
        public string? CustomerName { get; set; }
        public string? CustomerPhone { get; set; }
        public string? Notes { get; set; }
    }

    public class CheckoutItem
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
    }
}