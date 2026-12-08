using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace KolevMetal.ViewModels.Inquiry
{
    public class InquiryCreateViewModel
    {
        [Required(ErrorMessage = "Въведете Вашето име.")]
        [StringLength(100)]
        [Display(Name = "Име и фамилия")]
        public string Name { get; set; } = string.Empty;

        [StringLength(150)]
        [Display(Name = "Фирма")]
        public string? CompanyName { get; set; }

        [Required(ErrorMessage = "Въведете имейл адрес.")]
        [EmailAddress(ErrorMessage = "Невалиден имейл адрес.")]
        [StringLength(150)]
        [Display(Name = "Имейл адрес")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Въведете телефон.")]
        [Phone(ErrorMessage = "Невалиден телефонен номер.")]
        [StringLength(30)]
        [Display(Name = "Телефон")]
        public string Phone { get; set; } = string.Empty;

        [Range(1, int.MaxValue,
            ErrorMessage = "Изберете услуга.")]
        [Display(Name = "Услуга")]
        public int ServiceId { get; set; }

        [Required(ErrorMessage = "Въведете заглавие.")]
        [StringLength(200)]
        [Display(Name = "Заглавие на проекта")]
        public string Subject { get; set; } = string.Empty;

        [Required(ErrorMessage = "Опишете Вашия проект.")]
        [StringLength(5000, MinimumLength = 10,
            ErrorMessage = "Описанието трябва да бъде между 10 и 5000 символа.")]
        [Display(Name = "Описание на проекта")]
        public string Description { get; set; } = string.Empty;

        [Display(Name = "Прикачени файлове")]
        public List<IFormFile> Files { get; set; } = new();

        [BindNever]
        [ValidateNever]
        public List<SelectListItem> Services { get; set; } = new();
    }
}