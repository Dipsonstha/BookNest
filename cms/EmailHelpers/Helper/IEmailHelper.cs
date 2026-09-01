using MimeKit;
using ModelEntities.SystemManageModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EmailHelper.Helper
{
    public interface IEmailHelper
    {
        void SendEmail(string emailSubject, string fromName, string fromEmailID,
          string toName, string toEmailID, string stmMessage, SMTPAuthProvider objSMTPAuthProvider);
        Task SendEmailAsync(string emailSubject, string fromName, string fromEmailID,
            string toName, string toEmailID, string stmMessage, SMTPAuthProvider objSMTPAuthProvider);
        Task SendEmailWithAttachmentAsync(string emailSubject, string fromName, string fromEmailID,
           string toName, string toEmailID, string stmMessage, BodyBuilder messageBody,
           SMTPAuthProvider objSMTPAuthProvider);
        Task ForgetEmail(string emailid, SMTPAuthProvider objSMTPAuthProvider,
             string template,
             string suject);
    }
}
