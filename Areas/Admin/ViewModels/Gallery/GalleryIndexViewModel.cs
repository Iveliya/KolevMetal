using Microsoft.AspNetCore.Mvc.Rendering;

namespace KolevMetal.Areas.Admin.ViewModels.Gallery
{
    public class GalleryIndexViewModel
    {
        public List<GalleryListItemViewModel> Images { get; set; }
            = new();

        public List<SelectListItem> Categories { get; set; }
            = new();

        public string? SearchTerm { get; set; }

        public string? Category { get; set; }

        public string Status { get; set; } = "all";

        public string Sort { get; set; } = "position";

        public int TotalImages { get; set; }

        public int ActiveImages { get; set; }

        public int InactiveImages { get; set; }

        public int TotalCategories { get; set; }
    }
}