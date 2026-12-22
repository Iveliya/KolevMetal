namespace KolevMetal.ViewModels.Review
{
    public class ReviewItemViewModel
    {
        public string CustomerName { get; set; } = null!;

        public int Rating { get; set; }

        public string Comment { get; set; } = null!;

        public DateTime CreatedOn { get; set; }
    }
}