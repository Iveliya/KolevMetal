using KolevMetal.Entities.Enums;

namespace KolevMetal.ViewModels.Order
{
    public class OrderHistoryViewModel
    {
        public int Id { get; set; }

        public string OrderNumber { get; set; } = null!;

        public DateTime CreatedOn { get; set; }

        public decimal TotalAmount { get; set; }

        public OrderStatus Status { get; set; }

        public List<OrderItemViewModel> Items { get; set; } = new();

        public int TotalQuantity => Items.Sum(i => i.Quantity);

        public string StatusName => Status switch
        {
            OrderStatus.Pending => "Очаква потвърждение",

            OrderStatus.Confirmed => "Потвърдена",

            OrderStatus.Processing => "В обработка",

            OrderStatus.Completed => "Завършена",

            OrderStatus.Cancelled => "Отменена",

            _ => "Неизвестен статус"
        };

        public string StatusCssClass => Status switch
        {
            OrderStatus.Pending => "status-pending",

            OrderStatus.Confirmed => "status-confirmed",

            OrderStatus.Processing => "status-processing",

            OrderStatus.Completed => "status-completed",

            OrderStatus.Cancelled => "status-cancelled",

            _ => string.Empty
        };
    }
}
