namespace KolevMetal.Areas.Admin.ViewModels.Product
{
    public class ProductListItemViewModel
    {
        public int Id { get; set; }

        public string Name { get; set; } = null!;

        public string CategoryName { get; set; } = null!;

        public decimal Price { get; set; }

        public int StockQuantity { get; set; }

        public bool IsActive { get; set; }

        public bool CategoryIsActive { get; set; }

        public string? ImageUrl { get; set; }

        public int ImagesCount { get; set; }

        public bool HasOrders { get; set; }
    }
}