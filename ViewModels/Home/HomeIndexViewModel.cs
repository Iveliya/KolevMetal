
namespace KolevMetal.ViewModels.Home;

public class HomeIndexViewModel
{
    public List<HomeProductViewModel> Products { get; set; } = new();
}

public class HomeProductViewModel
{
    public string Name { get; set; } = string.Empty;

    public string CategoryName { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public string? ImageUrl { get; set; }
}
