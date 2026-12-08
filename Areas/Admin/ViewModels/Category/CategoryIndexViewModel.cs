namespace KolevMetal.Areas.Admin.ViewModels.Category
{
    public class CategoryIndexViewModel
    {
        public List<CategoryListItemViewModel> Categories
        { get; set; } = new();

        public string? SearchTerm { get; set; }

        public string Status { get; set; } = "all";

        public int TotalCategories { get; set; }

        public int ActiveCategories { get; set; }

        public int InactiveCategories { get; set; }
    }
}