using System.ComponentModel.DataAnnotations;

namespace KolevMetal.Entities
{
    public class ShoppingCartItem
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = null!;

        public ApplicationUser User { get; set; } = null!;

        public int ProductId { get; set; }

        public Product Product { get; set; } = null!;

        [Range(1, 999)]
        public int Quantity { get; set; }

        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
    }
}