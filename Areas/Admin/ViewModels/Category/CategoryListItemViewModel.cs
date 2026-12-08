namespace KolevMetal.Areas.Admin.ViewModels.Category
{
    public class CategoryListItemViewModel
    {
        public int Id { get; set; }

        public string Name { get; set; } = null!;

        public string? Description { get; set; }

        public bool IsActive { get; set; }

        public int ProductsCount { get; set; }
    }
}