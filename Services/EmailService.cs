using KolevMetal.Models;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace KolevMetal.Services
{
    public class EmailService : IEmailService
    {
        private readonly EmailSettings settings;
        private readonly ILogger<EmailService> logger;

        public EmailService(
            IOptions<EmailSettings> options,
            ILogger<EmailService> logger)
        {
            this.settings = options.Value;
            this.logger = logger;
        }

        public async Task SendEmailAsync(
            string toEmail,
            string subject,
            string htmlMessage)
        {
            var message = new MimeMessage();

            message.From.Add(
                new MailboxAddress(
                    settings.SenderName,
                    settings.SenderEmail));

            message.To.Add(
                MailboxAddress.Parse(toEmail));

            message.Subject = subject;

            message.Body = new TextPart("html")
            {
                Text = htmlMessage
            };

            using var client = new SmtpClient();

            using var cancellation =
                new CancellationTokenSource(
                    TimeSpan.FromSeconds(20));

            await client.ConnectAsync(
                settings.SmtpServer,
                settings.Port,
                SecureSocketOptions.SslOnConnect,
                cancellation.Token);

            await client.AuthenticateAsync(
                settings.Username,
                settings.Password,
                cancellation.Token);

            await client.SendAsync(
                message,
                cancellation.Token);

            await client.DisconnectAsync(
                true,
                cancellation.Token);
        }

        public async Task<bool> TrySendEmailAsync(
            string toEmail,
            string subject,
            string htmlMessage)
        {
            try
            {
                await SendEmailAsync(
                    toEmail,
                    subject,
                    htmlMessage);

                return true;
            }
            catch (Exception ex)
            {
                logger.LogError(
                    "Email sending failed: {ErrorType}",
                    ex.GetType().Name);

                return false;
            }
        }

        public async Task<bool> NotifyAdminAsync(
            string subject,
            string htmlMessage)
        {
            return await TrySendEmailAsync(
                settings.AdminEmail,
                subject,
                htmlMessage);
        }
    }
}