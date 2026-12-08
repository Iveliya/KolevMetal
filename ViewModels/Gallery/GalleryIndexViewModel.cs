namespace KolevMetal.ViewModels.Gallery
{
    public class GalleryIndexViewModel
    {
        public List<GalleryImageViewModel> Images { get; set; }
            = new();

        public List<string> Categories { get; set; }
            = new();
    }
}
