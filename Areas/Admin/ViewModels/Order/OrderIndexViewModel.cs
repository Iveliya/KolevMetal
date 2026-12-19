using Microsoft.AspNetCore.Mvc.Rendering;

namespace KolevMetal.Areas.Admin.ViewModels.Order
{
    public class OrderIndexViewModel
    {
        public List<OrderListItemViewModel> Orders { get; set; }
            = new();

        public List<SelectListItem> Statuses { get; set; }
            = new();

        public string? SearchTerm { get; set; }

        public string Status { get; set; } = "all";

        public string Sort { get; set; } = "newest";

        public DateTime? DateFrom { get; set; }

        public DateTime? DateTo { get; set; }

        public int TotalOrders { get; set; }

        public int PendingOrders { get; set; }

        public int ConfirmedOrders { get; set; }

        public int ProcessingOrders { get; set; }

        public int CompletedOrders { get; set; }

        public int CancelledOrders { get; set; }

        public decimal CompletedRevenue { get; set; }
    }
}