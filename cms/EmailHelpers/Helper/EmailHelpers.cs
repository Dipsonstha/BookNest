using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using ModelEntities.SystemManageModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EmailHelper.Helper
{
    public class EmailHelpers : IEmailHelper
    {
        public EmailHelpers()
        {
            //string ccEmail = new AppSettingData(environment).CCEmail();
            //string ccName = new AppSettingData(environment).CCName();
        }

        public void SendEmail(string emailSubject, string fromName, string fromEmailID,
           string toName, string toEmailID, string stmMessage, SMTPAuthProvider objSMTPAuthProvider)
        {
            BodyBuilder bodyBuilder = new BodyBuilder();
            bodyBuilder.HtmlBody = stmMessage;
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(fromName, fromEmailID));
            message.To.Add(new MailboxAddress(toName, toEmailID));
            message.Subject = emailSubject;
            message.Body = bodyBuilder.ToMessageBody();
            using var client = new SmtpClient();
            client.Connect(objSMTPAuthProvider.SMTPServerAddress, objSMTPAuthProvider.SMTPPort, objSMTPAuthProvider.SMTPUsesSSL);
            client.AuthenticationMechanisms.Remove("XOAUTH2");
            // Note: since we don't have an OAuth2 token, disable 	
            // the XOAUTH2 authentication mechanism.     
            client.Authenticate(objSMTPAuthProvider.SMTPUserName, objSMTPAuthProvider.SMTPPassword);
            client.Send(message);
            client.Disconnect(true);
        }
        public async Task SendEmailAsync(string emailSubject, string fromName, string fromEmailID,
            string toName, string toEmailID, string stmMessage, SMTPAuthProvider objSMTPAuthProvider)
        {
            try
            {
                BodyBuilder bodyBuilder = new BodyBuilder();
                bodyBuilder.HtmlBody = stmMessage;
                var message = new MimeMessage();
                message.From.Add(new MailboxAddress(fromName, fromEmailID));
                message.To.Add(new MailboxAddress(toName, toEmailID));
                message.Subject = emailSubject;
                message.Body = bodyBuilder.ToMessageBody();
                using var client = new SmtpClient();
                await client.ConnectAsync(
                   objSMTPAuthProvider.SMTPServerAddress,
                   objSMTPAuthProvider.SMTPPort,
                    SecureSocketOptions.SslOnConnect
                   ).ConfigureAwait(false);
                client.AuthenticationMechanisms.Remove("XOAUTH2");
                await client.AuthenticateAsync(objSMTPAuthProvider.SMTPUserName, objSMTPAuthProvider.SMTPPassword);
                await client.SendAsync(message).ConfigureAwait(false);
                await client.DisconnectAsync(true).ConfigureAwait(false);
            }
            catch (System.Exception ex)
            {
                throw ex;
            }

        }


        public async Task SendEmailWithAttachmentAsync(string emailSubject,
            string fromName, string fromEmailID,
           string toName, string toEmailID, string stmMessage,
           BodyBuilder messageBodyWithAttachment,
           SMTPAuthProvider objSMTPAuthProvider)
        {
            try
            {
                BodyBuilder bodyBuilder = new BodyBuilder();
                bodyBuilder = messageBodyWithAttachment;
                bodyBuilder.HtmlBody = stmMessage;
                var message = new MimeMessage();
                message.From.Add(new MailboxAddress(fromName, fromEmailID));
                message.To.Add(new MailboxAddress(toName, toEmailID));
                message.Cc.Add(new MailboxAddress(objSMTPAuthProvider.CCName, objSMTPAuthProvider.CCEmail));
                message.Subject = emailSubject;
                message.Body = bodyBuilder.ToMessageBody();
                using var client = new SmtpClient();
                await client.ConnectAsync(
                   objSMTPAuthProvider.SMTPServerAddress,
                   objSMTPAuthProvider.SMTPPort,
                    SecureSocketOptions.SslOnConnect
                   ).ConfigureAwait(false);
                client.AuthenticationMechanisms.Remove("XOAUTH2");
                await client.AuthenticateAsync(objSMTPAuthProvider.SMTPUserName, objSMTPAuthProvider.SMTPPassword);
                await client.SendAsync(message).ConfigureAwait(false);
                await client.DisconnectAsync(true).ConfigureAwait(false);
            }
            catch (System.Exception ex)
            {
                throw ex;
            }

        }
        public async Task ForgetEmail(string emailid, SMTPAuthProvider objSMTPAuthProvider,
             string template,
             string suject)
        {
            try
            {
                BodyBuilder bodyBuilder = new BodyBuilder();
                bodyBuilder.HtmlBody = template;
                var message = new MimeMessage();
                //message.From.Add(new MailboxAddress(objSMTPAuthProvider.CCName, objSMTPAuthProvider.CCEmail));
                message.From.Add(new MailboxAddress(objSMTPAuthProvider.CCName ?? "", objSMTPAuthProvider.CCEmail ?? ""));
                message.To.Add(new MailboxAddress(emailid, emailid));
                //message.Cc.Add(new MailboxAddress(objSMTPAuthProvider.CCName, objSMTPAuthProvider.CCEmail));

                if (!string.IsNullOrWhiteSpace(objSMTPAuthProvider.CCName) &&
         !string.IsNullOrWhiteSpace(objSMTPAuthProvider.CCEmail))
                {
                    message.Cc.Add(new MailboxAddress(objSMTPAuthProvider.CCName, objSMTPAuthProvider.CCEmail));
                }

                message.Subject = suject;
                message.Body = bodyBuilder.ToMessageBody();
                using var client = new SmtpClient();
                await client.ConnectAsync(
                   objSMTPAuthProvider.SMTPServerAddress,
                   objSMTPAuthProvider.SMTPPort,
                    SecureSocketOptions.SslOnConnect
                   ).ConfigureAwait(false);
                client.AuthenticationMechanisms.Remove("XOAUTH2");
                await client.AuthenticateAsync(objSMTPAuthProvider.SMTPUserName, objSMTPAuthProvider.SMTPPassword);
                await client.SendAsync(message).ConfigureAwait(false);
                await client.DisconnectAsync(true).ConfigureAwait(false);
            }
            catch (System.Exception ex)
            {
                throw ex;
            }
        }
    }
}
