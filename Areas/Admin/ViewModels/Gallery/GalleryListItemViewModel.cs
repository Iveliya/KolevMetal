namespace KolevMetal.Areas.Admin.ViewModels.Gallery
{
    public class GalleryListItemViewModel
    {
        public int Id { get; set; }

        public string Title { get; set; } = null!;

        public string? Description { get; set; }

        public string Category { get; set; } = null!;

        public string ImagePath { get; set; } = null!;

        public int SortOrder { get; set; }

        public bool IsActive { get; set; }

        public DateTime CreatedOn { get; set; }
    }
}