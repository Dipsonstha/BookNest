using ModelEntities.EmailTemplateEntities;
using ModelEntities.SystemManageModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CMSEngineV2.Supports
{
    public class EmailTemplates
    {
        public EmailTemplateInfo GetEmailTemplateByName(string templatename)
        {



            EmailTemplateInfo emailTemplate = new EmailTemplateInfo();
            templatename = templatename.ToLower();
            if (templatename == "signup")
            {
                emailTemplate.Template = "Hi <b>[name]</b>,<br/> Thanks for getting started with our [company]!" +
                "We need a little more information to complete your registration, including a confirmation of your email address." +
                "Click below to confirm your email address: <a href='[link]'>Verify</a>" +
                "<br/>If you have problems, please paste the [link] URL into your web browser.";
                emailTemplate.EmailSubject = "Activate your [company] account";
            }
            else if(templatename=="forgotpassword")
            {
                emailTemplate.Template = "Trouble signing in? Resetting your password is easy." +
                    "Just press the button below and follow the instructions.We’ll have you up and running in no time." +
                    "<a href='[link]'>Change Password</a> If you did not make this request then please ignore this email." +
                "<br/>If you have problems, please paste the [link] URL into your web browser.";
                emailTemplate.EmailSubject = "Password Request of [company] account";
               
            }
            return emailTemplate;
        }
    }
}
