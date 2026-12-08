namespace KolevMetal.ViewModels.Order
{
    public class OrderSuccessViewModel
    {
        public string OrderNumber { get; set; } = null!;

        public string CustomerName { get; set; } = null!;

        public decimal TotalAmount { get; set; }

        public int TotalQuantity { get; set; }

        public DateTime CreatedOn { get; set; }
    }
}
