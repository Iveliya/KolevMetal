namespace KolevMetal.ViewModels.Review
{
    public class ReviewIndexViewModel
    {
        public List<ReviewItemViewModel> Reviews { get; set; }
            = new();

        public ReviewFormViewModel Form { get; set; }
            = new();

        public double AverageRating { get; set; }

        public int TotalReviews { get; set; }
    }
}