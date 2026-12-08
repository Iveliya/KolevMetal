using KolevMetal.Entities.Enums;

namespace KolevMetal.ViewModels.Inquiry
{
    public class InquiryListViewModel
    {
        public int Id { get; set; }

        public string Subject { get; set; } = null!;

        public string ServiceName { get; set; } = null!;

        public InquiryStatus Status { get; set; }

        public DateTime CreatedOn { get; set; }

        public int FilesCount { get; set; }

        public string InquiryNumber => $"KM-INQ-{Id:D6}";

        public string StatusName => Status switch
        {
            InquiryStatus.New => "Ново запитване",
            InquiryStatus.InProgress => "В обработка",
            InquiryStatus.Answered => "Получен отговор",
            InquiryStatus.Closed => "Приключено",
            _ => "Неизвестен статус"
        };

        public string StatusClass => Status switch
        {
            InquiryStatus.New => "status-new",
            InquiryStatus.InProgress => "status-progress",
            InquiryStatus.Answered => "status-answered",
            InquiryStatus.Closed => "status-closed",
            _ => string.Empty
        };
    }
}