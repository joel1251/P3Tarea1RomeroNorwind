namespace nortwind.Models
{
    public class CartItemViewModel
    {
        public short ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
        
        public decimal Subtotal => UnitPrice * Quantity;
    }
}
