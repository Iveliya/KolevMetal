using KolevMetal.Entities.Enums;

namespace KolevMetal.Areas.Admin.ViewModels.Inquiry
{
    public class InquiryListItemViewModel
    {
        public int Id { get; set; }

        public string InquiryNumber => $"KM-INQ-{Id:D6}";

        public string Name { get; set; } = null!;

        public string Email { get; set; } = null!;

        public string Phone { get; set; } = null!;

        public string Subject { get; set; } = null!;

        public string ServiceName { get; set; } = null!;

        public InquiryStatus Status { get; set; }

        public DateTime CreatedOn { get; set; }

        public int FilesCount { get; set; }

        public bool IsRegisteredCustomer { get; set; }
    }
}