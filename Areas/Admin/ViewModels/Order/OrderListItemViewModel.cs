using KolevMetal.Entities.Enums;

namespace KolevMetal.Areas.Admin.ViewModels.Order
{
    public class OrderListItemViewModel
    {
        public int Id { get; set; }

        public string OrderNumber { get; set; } = null!;

        public string CustomerName { get; set; } = null!;

        public string Email { get; set; } = null!;

        public string Phone { get; set; } = null!;

        public decimal TotalAmount { get; set; }

        public OrderStatus Status { get; set; }

        public DateTime CreatedOn { get; set; }

        public int TotalQuantity { get; set; }

        public bool IsRegisteredCustomer { get; set; }
    }
}