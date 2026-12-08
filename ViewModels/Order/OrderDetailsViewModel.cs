namespace KolevMetal.ViewModels.Order
{
    public class OrderDetailsViewModel : OrderHistoryViewModel
    {
        public string CustomerName { get; set; } = null!;

        public string Email { get; set; } = null!;

        public string Phone { get; set; } = null!;

        public string DeliveryAddress { get; set; } = null!;

        public string? Notes { get; set; }
    }
}
