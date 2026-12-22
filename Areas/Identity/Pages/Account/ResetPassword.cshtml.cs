
using System.ComponentModel.DataAnnotations;
using System.Text;
using KolevMetal.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;

namespace KolevMetal.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class ResetPasswordModel : PageModel
{
    private readonly UserManager<ApplicationUser> userManager;

    public ResetPasswordModel(
        UserManager<ApplicationUser> userManager)
    {
        this.userManager = userManager;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public class InputModel
    {
        [Required(ErrorMessage = "Въведете имейл.")]
        [EmailAddress(ErrorMessage = "Въведете валиден имейл.")]
        [Display(Name = "Имейл")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Въведете нова парола.")]
        [StringLength(100, MinimumLength = 6,
            ErrorMessage = "Паролата трябва да съдържа между 6 и 100 символа.")]
        [DataType(DataType.Password)]
        [Display(Name = "Нова парола")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Потвърдете паролата.")]
        [DataType(DataType.Password)]
        [Display(Name = "Потвърди паролата")]
        [Compare(nameof(Password),
            ErrorMessage = "Паролите не съвпадат.")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Required]
        public string Code { get; set; } = string.Empty;
    }

    public IActionResult OnGet(string? code = null)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return RedirectToPage("./ForgotPassword");
        }

        try
        {
            Input = new InputModel
            {
                Code = Encoding.UTF8.GetString(
                    WebEncoders.Base64UrlDecode(code))
            };
        }
        catch (FormatException)
        {
            return RedirectToPage("./ForgotPassword");
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var user = await userManager.FindByEmailAsync(
            Input.Email.Trim());

        if (user == null)
        {
            ModelState.AddModelError(
                string.Empty,
                "Линкът е невалиден или е изтекъл. " +
                "Заявете нов линк за възстановяване.");

            return Page();
        }

        var result = await userManager.ResetPasswordAsync(
            user,
            Input.Code,
            Input.Password);

        if (result.Succeeded)
        {
            return RedirectToPage(
                "./ResetPasswordConfirmation");
        }

        foreach (var error in result.Errors)
        {
            var message = error.Code switch
            {
                "InvalidToken" =>
                    "Линкът е невалиден или е изтекъл. " +
                    "Заявете нов линк за възстановяване.",

                "PasswordTooShort" =>
                    $"Паролата трябва да съдържа поне " +
                    $"{userManager.Options.Password.RequiredLength} символа.",

                "PasswordRequiresDigit" =>
                    "Паролата трябва да съдържа поне една цифра.",

                "PasswordRequiresLower" =>
                    "Паролата трябва да съдържа поне една малка буква.",

                "PasswordRequiresUpper" =>
                    "Паролата трябва да съдържа поне една главна буква.",

                "PasswordRequiresNonAlphanumeric" =>
                    "Паролата трябва да съдържа поне един специален символ.",

                "PasswordRequiresUniqueChars" =>
                    "Паролата трябва да съдържа повече различни символи.",

                _ => "Паролата не отговаря на изискванията " +
                     "или промяната е неуспешна."
            };

            ModelState.AddModelError(string.Empty, message);
        }

        return Page();
    }
}
