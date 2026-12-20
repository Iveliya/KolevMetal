using Microsoft.AspNetCore.Mvc.Rendering;

namespace KolevMetal.Areas.Admin.ViewModels.Inquiry
{
    public class InquiryIndexViewModel
    {
        public List<InquiryListItemViewModel> Inquiries { get; set; }
            = new();

        public List<SelectListItem> Services { get; set; }
            = new();

        public List<SelectListItem> Statuses { get; set; }
            = new();

        public string? SearchTerm { get; set; }

        public int? ServiceId { get; set; }

        public string Status { get; set; } = "all";

        public string Sort { get; set; } = "newest";

        public DateTime? DateFrom { get; set; }

        public DateTime? DateTo { get; set; }

        public int TotalInquiries { get; set; }

        public int NewInquiries { get; set; }

        public int InProgressInquiries { get; set; }

        public int AnsweredInquiries { get; set; }

        public int ClosedInquiries { get; set; }

        public int TotalFiles { get; set; }
    }
}