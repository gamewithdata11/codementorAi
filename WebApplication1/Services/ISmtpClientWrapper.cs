using System.Net;
using System.Net.Mail;

namespace CodeMentorAI.Services
{
    public interface ISmtpClientWrapper
    {
        Task SendAsync(
            MailMessage message,
            string smtpServer,
            int smtpPort,
            NetworkCredential credentials);
    }
}