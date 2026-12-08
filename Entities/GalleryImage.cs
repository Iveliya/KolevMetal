using System.ComponentModel.DataAnnotations;

namespace KolevMetal.Entities
{
    public class GalleryImage
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(150)]
        public string Title { get; set; } = null!;

        [MaxLength(1000)]
        public string? Description { get; set; }

        [Required]
        [MaxLength(100)]
        public string Category { get; set; } = null!;

        [Required]
        [MaxLength(500)]
        public string ImagePath { get; set; } = null!;

        public int SortOrder { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedOn { get; set; }
            = DateTime.UtcNow;
    }
}
