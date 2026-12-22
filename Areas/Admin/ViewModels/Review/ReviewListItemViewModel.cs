namespace KolevMetal.Areas.Admin.ViewModels.Review
{
    public class ReviewListItemViewModel
    {
        public int Id { get; set; }

        public string CustomerName { get; set; } = null!;

        public string? Email { get; set; }

        public int Rating { get; set; }

        public string Comment { get; set; } = null!;

        public DateTime CreatedOn { get; set; }

        public bool IsApproved { get; set; }
    }
}