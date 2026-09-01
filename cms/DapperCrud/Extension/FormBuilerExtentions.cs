using DapperCrud.Attribute;
using DapperCrud.Context;
using DapperCrud.ENUM;
using Microsoft.AspNetCore.Localization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;

namespace DapperCrud.Extension
{
    public static class FormBuilerExtentions
    {
        public static void AutoFill(this object obj)
        {
            try
            {


                if (!obj.GetType().GetTypeInfo().IsClass)
                    return;
                var type = obj.GetType();
                foreach (var prop in type.GetProperties())
                {

                    var customAtt = prop.GetCustomAttribute<AutoFillAttribute>();
                    if (customAtt != null)
                    {
                        if (customAtt.HasFixedValue)
                        {

                            var typedDefValue = Convert.ChangeType(customAtt.DefaultValue, prop.PropertyType);
                            if (null != prop && prop.CanWrite)
                            {
                                prop.SetValue(obj, typedDefValue, null);
                            }


                        }
                        else
                        {
                            switch (customAtt.fillBy)
                            {
                                case AutoFillProperty.CurrentCulture:
                                    if (ContextResolver.Context == null)
                                    {
                                        customAtt.DefaultValue = "en-US";
                                    }
                                    else
                                    {
                                        var rqf = ContextResolver.Context?.Features.Get<IRequestCultureFeature>();
                                        // Culture contains the information of the requested culture
                                        var culture = rqf.RequestCulture.Culture.ToString();
                                        customAtt.DefaultValue = culture;
                                    }

                                    break;
                                case AutoFillProperty.CurrentUser:
                                    if (ContextResolver.Context == null)
                                    {
                                        customAtt.DefaultValue = "";
                                    }
                                    else
                                    {
                                        var claim =
                                            ContextResolver.Context.User.Claims.SingleOrDefault(c => c.Type == "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name");
                                            //ContextResolver.Context.User.Claims.SingleOrDefault(c => c.Type == "EmailID");
                                        customAtt.DefaultValue = claim == null ? string.Empty : claim.Value;
                                    }




                                    break;
                                case AutoFillProperty.CurrentDate:
                                    customAtt.DefaultValue = DateTime.Now;

                                    break;
                                case AutoFillProperty.CurrentUtcDate:
                                    customAtt.DefaultValue = DateTime.UtcNow;
                                    break;
                                case AutoFillProperty.CurrentUserId:
                                    if (ContextResolver.Context == null)
                                    {
                                        customAtt.DefaultValue = 0;
                                    }
                                    else
                                    {
                                        var userId =
                                            ContextResolver.Context.User.Claims.SingleOrDefault(c => c.Type == "IdUid");
                                        customAtt.DefaultValue =
                                            userId == null ? 0 : Convert.ToInt32(userId.Value.ToString());
                                    }
                                    break;

                                case AutoFillProperty.CurrentGuidUserId:
                                    if (ContextResolver.Context == null)
                                    {
                                        customAtt.DefaultValue = 0;
                                    }
                                    else
                                    {
                                        var userId =
                                            ContextResolver.Context.User.Claims.SingleOrDefault(c => c.Type == "UserID");
                                        customAtt.DefaultValue =
                                            userId == null ? Guid.Empty : Guid.Parse(userId.Value.ToString());
                                    }

                                    break;


                            }

                            var typedDefValue = Convert.ChangeType(customAtt.DefaultValue, prop.PropertyType);
                            if (null != prop && prop.CanWrite)
                            {
                                prop.SetValue(obj, typedDefValue, null);
                            }
                        }

                        //System.TypeCode typeCode = System.Type.GetTypeCode(prop.PropertyType);
                        //if (customAtt.GetCurrentUser)
                        //{

                        //    //TODO:: fetch username
                        //    // customAtt.DefaultValue = UserHelper.UserName;
                        //    customAtt.DefaultValue = "Admin";// ContextResolver.Context.User.Identity.Name;
                        //}
                        //else
                        //    customAtt.DefaultValue = customAtt.IsDate ? DateTime.Now : customAtt.DefaultValue;




                    }
                }

            }
            catch (Exception e)
            {
                System.Console.WriteLine(e);

            }
        }
    }
}
