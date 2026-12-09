using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace KolevMetal.Areas.Admin.ViewModels.Product
{
    public class ProductFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Въведете име на продукта.")]
        [MaxLength(150, ErrorMessage =
            "Името не може да надвишава 150 символа.")]
        [Display(Name = "Име на продукта")]
        public string Name { get; set; } = null!;

        [Required(ErrorMessage = "Въведете описание.")]
        [Display(Name = "Описание")]
        public string Description { get; set; } = null!;

        [Range(typeof(decimal), "0.01", "99999999.99",
    ParseLimitsInInvariantCulture = true,
    ErrorMessage = "Въведете валидна цена.")]
        [Display(Name = "Цена (€)")]
        public decimal Price { get; set; }

        [Range(0, int.MaxValue,
            ErrorMessage = "Наличността не може да бъде отрицателна.")]
        [Display(Name = "Налично количество")]
        public int StockQuantity { get; set; }

        [Range(1, int.MaxValue,
            ErrorMessage = "Изберете категория.")]
        [Display(Name = "Категория")]
        public int CategoryId { get; set; }

        [Display(Name = "Активен продукт")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Снимки на продукта")]
        public List<IFormFile> NewImages
        { get; set; } = new();

        [ValidateNever]
        public List<SelectListItem> Categories
        { get; set; } = new();

        [ValidateNever]
        public List<ProductImageViewModel> ExistingImages
        { get; set; } = new();
    }
}