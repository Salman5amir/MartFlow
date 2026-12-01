namespace SuperShopManagement.Models
{
    // What the checkout page sends. Prices are NOT sent: the server reads them from the database.
    public class PlaceOrderRequest
    {
        public List<CheckoutItem> Items { get; set; } = new();
        public string? FullName { get; set; }
        public string? Phone { get; set; }
        public string? Address { get; set; }
        public string? Notes { get; set; }
    }
}