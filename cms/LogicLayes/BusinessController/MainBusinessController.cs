
using System;
using System.Collections.Generic;
using System.Text;


namespace LogicLayers.BusinessController
{
    public class MainBusinessController
    {
        internal DateTime CurrentDatetime
        {
            get
            {
                return DateTime.UtcNow;
            }
        }
        //public string PasswordHash(string password,int PasswordFormat,string PasswordSalt)
        //{
        //    string pass = EncDecEngine.HashedString(password, PasswordFormat, PasswordSalt);
        //    return pass;
        //}
        public string PasswordSalt()
        {
            return Guid.NewGuid().ToString();
        }
        public int NewPasswordFormat()
        {
            Random random = new Random();
            int code = random.Next(10000, 99999);
            return code;
        }
    }
}
