using System.Net;
using System.Net.Mail;

namespace CodeMentorAI.Services
{
    public class SmtpEmailTransport : IEmailTransport
    {
        private readonly ISmtpClientWrapper _smtpClientWrapper;

        public SmtpEmailTransport(ISmtpClientWrapper smtpClientWrapper)
        {
            _smtpClientWrapper = smtpClientWrapper;
        }

        public async Task SendAsync(
            MailMessage message,
            string smtpServer,
            int smtpPort,
            NetworkCredential credentials)
        {
            await _smtpClientWrapper.SendAsync(
                message,
                smtpServer,
                smtpPort,
                credentials);
        }
    }
}