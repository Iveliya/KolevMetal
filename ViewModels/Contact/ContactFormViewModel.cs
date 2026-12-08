using System.ComponentModel.DataAnnotations;

namespace KolevMetal.ViewModels.Contact
{
    public class ContactFormViewModel
    {
        [Required(ErrorMessage = "Моля, въведете Вашето име.")]
        [StringLength(100, ErrorMessage = "Името не може да надвишава 100 символа.")]
        [Display(Name = "Име и фамилия")]
        public string Name { get; set; } = string.Empty;


        [Required(ErrorMessage = "Моля, въведете имейл адрес.")]
        [EmailAddress(ErrorMessage = "Въведете валиден имейл адрес.")]
        [StringLength(150)]
        [Display(Name = "Имейл адрес")]
        public string Email { get; set; } = string.Empty;


        [Phone(ErrorMessage = "Въведете валиден телефонен номер.")]
        [StringLength(30)]
        [Display(Name = "Телефон")]
        public string? Phone { get; set; }


        [Required(ErrorMessage = "Моля, въведете тема на съобщението.")]
        [StringLength(200)]
        [Display(Name = "Относно")]
        public string Subject { get; set; } = string.Empty;


        [Required(ErrorMessage = "Моля, въведете Вашето съобщение.")]
        [StringLength(3000, MinimumLength = 10,
            ErrorMessage = "Съобщението трябва да съдържа между 10 и 3000 символа.")]
        [Display(Name = "Вашето съобщение")]
        public string Message { get; set; } = string.Empty;
    }
}