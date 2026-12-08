using System.ComponentModel.DataAnnotations;

namespace KolevMetal.Areas.Admin.ViewModels.Category
{
    public class CategoryFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Въведете име на категорията.")]
        [MaxLength(100, ErrorMessage =
            "Името не може да надвишава 100 символа.")]
        [Display(Name = "Име на категорията")]
        public string Name { get; set; } = null!;

        [Display(Name = "Описание")]
        public string? Description { get; set; }

        [Display(Name = "Активна категория")]
        public bool IsActive { get; set; } = true;
    }
}