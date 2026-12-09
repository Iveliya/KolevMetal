using Microsoft.AspNetCore.Mvc.Rendering;

namespace KolevMetal.Areas.Admin.ViewModels.Product
{
    public class ProductIndexViewModel
    {
        public List<ProductListItemViewModel> Products
        { get; set; } = new();

        public List<SelectListItem> Categories
        { get; set; } = new();

        public string? SearchTerm { get; set; }

        public int? CategoryId { get; set; }

        public string Status { get; set; } = "all";

        public string Sort { get; set; } = "newest";

        public int TotalProducts { get; set; }

        public int ActiveProducts { get; set; }

        public int InactiveProducts { get; set; }
    }
}