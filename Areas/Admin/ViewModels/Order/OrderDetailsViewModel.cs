using KolevMetal.Entities.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace KolevMetal.Areas.Admin.ViewModels.Order
{
    public class OrderDetailsViewModel
    {
        public int Id { get; set; }

        public string OrderNumber { get; set; } = null!;

        public string? UserId { get; set; }

        public string CustomerName { get; set; } = null!;

        public string Email { get; set; } = null!;

        public string Phone { get; set; } = null!;

        public string DeliveryAddress { get; set; } = null!;

        public string? Notes { get; set; }

        public decimal TotalAmount { get; set; }

        public OrderStatus Status { get; set; }

        public DateTime CreatedOn { get; set; }

        public List<OrderItemViewModel> Items { get; set; }
            = new();

        public List<SelectListItem> AvailableStatuses { get; set; }
            = new();

        public int TotalQuantity =>
            Items.Sum(i => i.Quantity);

        public bool IsRegisteredCustomer =>
            !string.IsNullOrEmpty(UserId);

        public bool CanChangeStatus =>
            Status != OrderStatus.Completed &&
            Status != OrderStatus.Cancelled;
    }
}