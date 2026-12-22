namespace KolevMetal.Areas.Admin.ViewModels.Contact
{
    public class ContactIndexViewModel
    {
        public List<ContactListItemViewModel> Messages { get; set; }
            = new();

        public string? SearchTerm { get; set; }

        public string Status { get; set; } = "all";

        public string Sort { get; set; } = "newest";

        public int TotalMessages { get; set; }

        public int ReadMessages { get; set; }

        public int UnreadMessages { get; set; }
    }
}