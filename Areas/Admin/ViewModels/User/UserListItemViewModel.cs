namespace KolevMetal.Areas.Admin.ViewModels.User
{
    public class UserListItemViewModel
    {
        public string Id { get; set; } = null!;

        public string FirstName { get; set; } = null!;

        public string LastName { get; set; } = null!;

        public string FullName => $"{FirstName} {LastName}";

        public string? Email { get; set; }

        public string? PhoneNumber { get; set; }

        public string? CompanyName { get; set; }

        public DateTime CreatedOn { get; set; }

        public List<string> Roles { get; set; } = new();

        public bool IsAdmin => Roles.Contains("Admin");

        public bool IsLocked { get; set; }

        public int OrdersCount { get; set; }

        public int InquiriesCount { get; set; }
    }
}