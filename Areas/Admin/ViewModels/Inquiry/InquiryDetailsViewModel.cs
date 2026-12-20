using KolevMetal.Entities.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace KolevMetal.Areas.Admin.ViewModels.Inquiry
{
    public class InquiryDetailsViewModel
    {
        public int Id { get; set; }

        public string InquiryNumber => $"KM-INQ-{Id:D6}";

        public string? UserId { get; set; }

        public string Name { get; set; } = null!;

        public string? CompanyName { get; set; }

        public string Email { get; set; } = null!;

        public string Phone { get; set; } = null!;

        public string Subject { get; set; } = null!;

        public string Description { get; set; } = null!;

        public string ServiceName { get; set; } = null!;

        public InquiryStatus Status { get; set; }

        public DateTime CreatedOn { get; set; }

        public List<InquiryFileViewModel> Files { get; set; }
            = new();

        public List<SelectListItem> AvailableStatuses { get; set; }
            = new();

        public int FilesCount => Files.Count;

        public bool IsRegisteredCustomer =>
            !string.IsNullOrEmpty(UserId);

        public bool CanChangeStatus =>
            Status != InquiryStatus.Closed;
    }
}