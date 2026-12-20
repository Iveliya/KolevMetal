using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace KolevMetal.Areas.Admin.ViewModels.Gallery
{
    public class GalleryFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Въведете заглавие.")]
        [MaxLength(150)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string? Description { get; set; }

        [Required(ErrorMessage = "Въведете категория.")]
        [MaxLength(100)]
        public string Category { get; set; } = string.Empty;

        [Range(0, 100000)]
        public int SortOrder { get; set; }

        public bool IsActive { get; set; } = true;

        public string? ExistingImagePath { get; set; }

        public List<IFormFile> Files { get; set; } = new();

        public List<string> ExistingCategories { get; set; }
            = new();
    }
}