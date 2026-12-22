namespace KolevMetal.Areas.Admin.ViewModels.Contact
{
    public class ContactDetailsViewModel
    {
        public int Id { get; set; }

        public string Name { get; set; } = null!;

        public string Email { get; set; } = null!;

        public string? Phone { get; set; }

        public string Subject { get; set; } = null!;

        public string Message { get; set; } = null!;

        public DateTime CreatedOn { get; set; }

        public bool IsRead { get; set; }
    }
}