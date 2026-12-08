using KolevMetal.Entities.Enums;

namespace KolevMetal.Areas.Admin.ViewModels
{
    public class DashboardViewModel
    {
        public int ProductsCount { get; set; }

        public int CategoriesCount { get; set; }

        public int OrdersCount { get; set; }

        public int PendingOrdersCount { get; set; }

        public int InquiriesCount { get; set; }

        public int NewInquiriesCount { get; set; }

        public int UsersCount { get; set; }

        public int UnreadMessagesCount { get; set; }

        public decimal CompletedOrdersAmount { get; set; }

        public List<DashboardOrderViewModel> RecentOrders
        { get; set; } = new();

        public List<DashboardInquiryViewModel> RecentInquiries
        { get; set; } = new();
    }

    public class DashboardOrderViewModel
    {
        public int Id { get; set; }

        public string OrderNumber { get; set; } = null!;

        public string CustomerName { get; set; } = null!;

        public decimal TotalAmount { get; set; }

        public DateTime CreatedOn { get; set; }

        public OrderStatus Status { get; set; }

        public string StatusName => Status switch
        {
            OrderStatus.Pending => "Очаква потвърждение",
            OrderStatus.Confirmed => "Потвърдена",
            OrderStatus.Processing => "В обработка",
            OrderStatus.Completed => "Завършена",
            OrderStatus.Cancelled => "Отказана",
            _ => "Неизвестен статус"
        };
    }

    public class DashboardInquiryViewModel
    {
        public int Id { get; set; }

        public string Subject { get; set; } = null!;

        public string CustomerName { get; set; } = null!;

        public string ServiceName { get; set; } = null!;

        public DateTime CreatedOn { get; set; }

        public InquiryStatus Status { get; set; }

        public string StatusName => Status switch
        {
            InquiryStatus.New => "Ново запитване",
            InquiryStatus.InProgress => "В обработка",
            InquiryStatus.Answered => "Получен отговор",
            InquiryStatus.Closed => "Приключено",
            _ => "Неизвестен статус"
        };
    }
}