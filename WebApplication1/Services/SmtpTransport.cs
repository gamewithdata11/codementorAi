using System.Net;
using System.Net.Mail;

namespace CodeMentorAI.Services
{
    public class SmtpTransport : ISmtpTransport
    {
        public async Task SendAsync(
            MailMessage message,
            string smtpServer,
            int smtpPort,
            NetworkCredential credentials)
        {
            using var smtpClient = new SmtpClient(
                smtpServer,
                smtpPort)
            {
                Credentials = credentials,
                EnableSsl = true,
                DeliveryMethod = SmtpDeliveryMethod.Network
            };

            await smtpClient.SendMailAsync(message);
        }
    }
}