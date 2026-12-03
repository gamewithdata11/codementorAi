using System.Net;
using System.Net.Mail;

namespace CodeMentorAI.Services
{
    public class SmtpClientWrapper : ISmtpClientWrapper
    {
        private readonly ISmtpTransport _smtpTransport;

        public SmtpClientWrapper(ISmtpTransport smtpTransport)
        {
            _smtpTransport = smtpTransport;
        }

        public Task SendAsync(
            MailMessage message,
            string smtpServer,
            int smtpPort,
            NetworkCredential credentials)
        {
            return _smtpTransport.SendAsync(
                message,
                smtpServer,
                smtpPort,
                credentials);
        }
    }
}