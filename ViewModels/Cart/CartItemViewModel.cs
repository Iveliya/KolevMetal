namespace KolevMetal.ViewModels.Cart
{
    public class CartItemViewModel
    {
        public int ProductId { get; set; }

        public string Name { get; set; } = null!;

        public string CategoryName { get; set; } = null!;

        public string? ImageUrl { get; set; }

        public decimal Price { get; set; }

        public int Quantity { get; set; }

        public decimal TotalPrice => Price * Quantity;
    }
}
