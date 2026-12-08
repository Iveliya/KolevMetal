namespace KolevMetal.ViewModels.Cart
{
    public class CartViewModel
    {
        public List<CartItemViewModel> Items { get; set; }
           = new();

        public decimal TotalPrice =>
            Items.Sum(item => item.TotalPrice);

        public int TotalQuantity =>
            Items.Sum(item => item.Quantity);
    }
}
