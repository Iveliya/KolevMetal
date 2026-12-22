using System.ComponentModel.DataAnnotations;

namespace KolevMetal.ViewModels.Review
{
    public class ReviewFormViewModel
    {
        [Range(1, 5,
            ErrorMessage = "Изберете оценка от 1 до 5 звезди.")]
        public int Rating { get; set; }

        [Required(ErrorMessage = "Въведете коментар.")]
        [StringLength(2000,
            MinimumLength = 10,
            ErrorMessage = "Коментарът трябва да бъде между 10 и 2000 символа.")]
        public string Comment { get; set; } = string.Empty;
    }
}