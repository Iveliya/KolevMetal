using KolevMetal.ViewModels.Cart;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;

namespace KolevMetal.ViewModels.Order
{
    public class CheckoutViewModel
    {
        [Required(ErrorMessage = "Въведете име и фамилия.")]
        [MaxLength(100)]
        [Display(Name = "Име и фамилия")]
        public string CustomerName { get; set; } = string.Empty;


        [Required(ErrorMessage = "Въведете имейл адрес.")]
        [EmailAddress(ErrorMessage = "Въведете валиден имейл адрес.")]
        [MaxLength(150)]
        [Display(Name = "Имейл адрес")]
        public string Email { get; set; } = string.Empty;


        [Required(ErrorMessage = "Въведете телефонен номер.")]
        [Phone(ErrorMessage = "Въведете валиден телефонен номер.")]
        [MaxLength(30)]
        [Display(Name = "Телефон")]
        public string Phone { get; set; } = string.Empty;


        [Required(ErrorMessage = "Въведете адрес за доставка.")]
        [MaxLength(300)]
        [Display(Name = "Адрес за доставка")]
        public string DeliveryAddress { get; set; } = string.Empty;


        [MaxLength(2000)]
        [Display(Name = "Допълнителна бележка")]
        public string? Notes { get; set; }


        [BindNever]
        [ValidateNever]
        public CartViewModel Cart { get; set; } = new();
    }
}
