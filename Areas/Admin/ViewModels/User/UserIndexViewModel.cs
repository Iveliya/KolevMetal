namespace KolevMetal.Areas.Admin.ViewModels.User
{
    public class UserIndexViewModel
    {
        public List<UserListItemViewModel> Users { get; set; }
            = new();

        public string? SearchTerm { get; set; }

        public string Role { get; set; } = "all";

        public string Status { get; set; } = "all";

        public string Sort { get; set; } = "newest";

        public int TotalUsers { get; set; }

        public int TotalAdmins { get; set; }

        public int TotalCustomers { get; set; }

        public int LockedUsers { get; set; }
    }
}