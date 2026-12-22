namespace KolevMetal.Areas.Admin.ViewModels.Review
{
    public class ReviewIndexViewModel
    {
        public List<ReviewListItemViewModel> Reviews { get; set; }
            = new();

        public string? SearchTerm { get; set; }

        public string Status { get; set; } = "all";

        public int? Rating { get; set; }

        public string Sort { get; set; } = "newest";

        public int TotalReviews { get; set; }

        public int ApprovedReviews { get; set; }

        public int PendingReviews { get; set; }

        public double AverageRating { get; set; }
    }
}