
using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Encodings.Web;
using KolevMetal.Data;
using KolevMetal.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;

namespace KolevMetal.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class ForgotPasswordModel : PageModel
{
    private readonly UserManager<ApplicationUser> userManager;
    private readonly IEmailService emailService;
    private readonly IConfiguration configuration;
    private readonly IWebHostEnvironment environment;

    public ForgotPasswordModel(
        UserManager<ApplicationUser> userManager,
        IEmailService emailService,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        this.userManager = userManager;
        this.emailService = emailService;
        this.configuration = configuration;
        this.environment = environment;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public class InputModel
    {
        [Required(ErrorMessage = "Въведете имейл.")]
        [EmailAddress(ErrorMessage = "Въведете валиден имейл.")]
        [Display(Name = "Имейл")]
        public string Email { get; set; } = string.Empty;
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var user = await userManager.FindByEmailAsync(
            Input.Email.Trim());

        if (user == null || string.IsNullOrWhiteSpace(user.Email))
        {
            return RedirectToPage("./ForgotPasswordConfirmation");
        }

        var code = await userManager
            .GeneratePasswordResetTokenAsync(user);

        code = WebEncoders.Base64UrlEncode(
            Encoding.UTF8.GetBytes(code));

        var resetPath = Url.Page(
            "/Account/ResetPassword",
            pageHandler: null,
            values: new { area = "Identity", code });

        var baseUrl = configuration["SiteSettings:BaseUrl"];

        if (string.IsNullOrWhiteSpace(baseUrl) &&
            environment.IsDevelopment())
        {
            baseUrl = $"{Request.Scheme}://{Request.Host}";
        }

        if (resetPath == null ||
            !Uri.TryCreate(baseUrl, UriKind.Absolute, out var siteUri) ||
            siteUri.Scheme != Uri.UriSchemeHttps)
        {
            return RedirectToPage("./ForgotPasswordConfirmation");
        }

        var callbackUrl = new Uri(siteUri, resetPath).AbsoluteUri;

        var content = $"""
            <p>Здравейте,</p>

            <p>Получихме заявка за възстановяване на
            паролата на Вашия профил в Колев Метал.</p>

            <p>За да зададете нова парола,
            натиснете бутона по-долу.</p>

            <div style="text-align:center;margin:30px 0;">
                <a href="{HtmlEncoder.Default.Encode(callbackUrl)}"
                   style="background:#ff6a00;color:#ffffff;
                          padding:15px 25px;text-decoration:none;
                          border-radius:5px;font-weight:bold;">
                    Промени паролата
                </a>
            </div>

            <p>Ако не сте заявили промяна на паролата,
            можете да игнорирате този имейл.</p>
            """;

        await emailService.TrySendEmailAsync(
            user.Email,
            "Колев Метал - Възстановяване на парола",
            EmailTemplates.Create(
                "Възстановяване на парола",
                content));

        return RedirectToPage("./ForgotPasswordConfirmation");
    }
}
