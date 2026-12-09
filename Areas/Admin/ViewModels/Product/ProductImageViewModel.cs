namespace KolevMetal.Areas.Admin.ViewModels.Product
{
    public class ProductImageViewModel
    {
        public int Id { get; set; }

        public string ImageUrl { get; set; } = null!;

        public bool IsMain { get; set; }

        public int SortOrder { get; set; }
    }
}