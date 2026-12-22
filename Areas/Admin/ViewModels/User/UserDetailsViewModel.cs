namespace KolevMetal.Areas.Admin.ViewModels.User
{
    public class UserDetailsViewModel : UserListItemViewModel
    {
        public bool EmailConfirmed { get; set; }

        public int ReviewsCount { get; set; }

        public bool IsCurrentUser { get; set; }

        public bool CanManage => !IsAdmin && !IsCurrentUser;
    }
}