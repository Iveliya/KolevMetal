namespace KolevMetal.ViewModels.Gallery
{
    public class GalleryImageViewModel
    {
        public int Id { get; set; }

        public string Title { get; set; } = null!;

        public string? Description { get; set; }

        public string Category { get; set; } = null!;

        public string ImageUrl { get; set; } = null!;
    }
}
