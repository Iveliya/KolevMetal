namespace KolevMetal.Areas.Admin.ViewModels.Inquiry
{
    public class InquiryFileViewModel
    {
        public int Id { get; set; }

        public string OriginalFileName { get; set; } = null!;

        public string? FileType { get; set; }

        public long FileSize { get; set; }

        public DateTime UploadedOn { get; set; }

        public string FormattedSize =>
            FileSize >= 1024 * 1024
                ? $"{FileSize / (1024.0 * 1024):F2} MB"
                : $"{FileSize / 1024.0:F2} KB";
    }
}