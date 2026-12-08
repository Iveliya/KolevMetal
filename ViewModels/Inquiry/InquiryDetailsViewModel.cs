namespace KolevMetal.ViewModels.Inquiry
{
    public class InquiryDetailsViewModel : InquiryListViewModel
    {
        public string Name { get; set; } = null!;

        public string? CompanyName { get; set; }

        public string Email { get; set; } = null!;

        public string Phone { get; set; } = null!;

        public string Description { get; set; } = null!;

        public List<InquiryFileViewModel> Files { get; set; } = new();
    }
}