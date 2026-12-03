using System.Net;
using System.Net.Mail;

namespace CodeMentorAI.Services
{
    public interface ISmtpTransport
    {
        Task SendAsync(
            MailMessage message,
            string smtpServer,
            int smtpPort,
            NetworkCredential credentials);
    }
}