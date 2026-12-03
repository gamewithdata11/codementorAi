
using System.Net;
using System.Net.Mail;

namespace CodeMentorAI.Services
{
    public class GmailEmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<GmailEmailService> _logger;
        private readonly IEmailTransport _emailTransport;

        public GmailEmailService(
            IConfiguration configuration,
            ILogger<GmailEmailService> logger,
            IEmailTransport? emailTransport = null)
        {
            _configuration = configuration;
            _logger = logger;
            _emailTransport = emailTransport ?? new SmtpEmailTransport(
                new SmtpClientWrapper(new SmtpTransport()));
        }

        public async Task SendEmailAsync(
            string toEmail,
            string subject,
            string body)
        {
            try
            {
                string smtpServer =
                    _configuration["EmailSettings:SmtpServer"]
                    ?? throw new InvalidOperationException(
                        "SMTP server is missing.");

                int smtpPort = int.Parse(
                    _configuration["EmailSettings:SmtpPort"]
                    ?? throw new InvalidOperationException(
                        "SMTP port is missing."));

                string senderName =
                    _configuration["EmailSettings:SenderName"]
                    ?? "CodeMentorAI";

                string senderEmail =
                    _configuration["EmailSettings:SenderEmail"]
                    ?? throw new InvalidOperationException(
                        "Sender email is missing.");

                string username =
                    _configuration["EmailSettings:Username"]
                    ?? throw new InvalidOperationException(
                        "SMTP username is missing.");

                string appPassword =
                    _configuration["EmailSettings:AppPassword"]
                    ?? throw new InvalidOperationException(
                        "SMTP App Password is missing.");

                using var message = new MailMessage
                {
                    From = new MailAddress(senderEmail, senderName),
                    Subject = subject,
                    Body = body,
                    IsBodyHtml = true
                };

                message.To.Add(toEmail);

                var credentials = new NetworkCredential(
                    username,
                    appPassword);

                await _emailTransport.SendAsync(
                    message,
                    smtpServer,
                    smtpPort,
                    credentials);

                _logger.LogInformation(
                    "Email accepted for delivery. Recipient: {Email}",
                    toEmail);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to send email. Recipient: {Email}",
                    toEmail);

                throw;
            }
        }
    }
}
