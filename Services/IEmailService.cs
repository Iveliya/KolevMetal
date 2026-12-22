namespace KolevMetal.Services
{
    public interface IEmailService
    {
        Task SendEmailAsync(
            string toEmail,
            string subject,
            string htmlMessage);

        Task<bool> TrySendEmailAsync(
            string toEmail,
            string subject,
            string htmlMessage);

        Task<bool> NotifyAdminAsync(
            string subject,
            string htmlMessage);
    }
}