using CommonServices.AppSettings;
using CommonServices.DataHandling;
using Microsoft.AspNetCore.Cryptography.KeyDerivation;
using ModelEntities.SystemManageModel;
using ModelEntities.Users;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace CommonServices.Password
{
    public class PasswordService
    {
        /// <summary>
        /// Hashes a password for storage. Always uses the current algorithm
        /// (PBKDF2-HMACSHA256); never use this to check a password, because comparing the
        /// result with <c>==</c> or <c>string.Equals</c> leaks timing and cannot read
        /// credentials written by an older algorithm. Use <see cref="VerifyPassword"/>.
        /// </summary>
        public string PasswordHash(string password, int PasswordFormat, string PasswordSalt)
        {
            if (PasswordSalt == null)
            {
                return string.Empty;
            }
            string pass = EncDecEngine.HashedString(password, PasswordFormat, PasswordSalt);
            return pass;
        }

        /// <summary>
        /// Checks a submitted password against a stored credential in constant time, across
        /// both the current and the legacy hash algorithm.
        /// </summary>
        /// <param name="needsRehash">
        /// True when the stored credential verified under the legacy algorithm. The caller may
        /// re-hash and store the password to migrate the account; nothing breaks if it does not.
        /// </param>
        /// <remarks>
        /// <para><b>Audit E-10, two defects.</b></para>
        /// <para>The comparison was <c>string.Equals</c>, which returns as soon as it meets a
        /// differing character. The time a login takes therefore varied with how much of the
        /// hash a guess got right, which is measurable across enough requests and lets an
        /// attacker reconstruct a stored hash byte by byte. <see cref="CryptographicOperations.FixedTimeEquals"/>
        /// always inspects every byte.</para>
        /// <para>The hash itself was PBKDF2-HMACSHA1. New credentials are now
        /// PBKDF2-HMACSHA256. Rather than invalidate every existing account, verification
        /// tries the current algorithm and falls back to the legacy one, reporting through
        /// <paramref name="needsRehash"/> that the credential is due for migration. The
        /// fallback can be deleted once no account still needs it.</para>
        /// </remarks>
        public bool VerifyPassword(
            string password,
            int passwordFormat,
            string passwordSalt,
            string storedHash,
            out bool needsRehash)
        {
            needsRehash = false;

            if (password == null || passwordSalt == null || string.IsNullOrEmpty(storedHash))
            {
                return false;
            }

            string current = EncDecEngine.HashedString(
                password, passwordFormat, passwordSalt, KeyDerivationPrf.HMACSHA256);
            if (FixedTimeEquals(current, storedHash))
            {
                return true;
            }

            string legacy = EncDecEngine.HashedString(
                password, passwordFormat, passwordSalt, KeyDerivationPrf.HMACSHA1);
            if (FixedTimeEquals(legacy, storedHash))
            {
                needsRehash = true;
                return true;
            }

            return false;
        }

        private static bool FixedTimeEquals(string computed, string stored)
        {
            // Both are base64 of a 32-byte PBKDF2 output, so the length is not a secret and
            // an early return on a mismatched length reveals nothing about the hash.
            byte[] computedBytes = Encoding.UTF8.GetBytes(computed ?? string.Empty);
            byte[] storedBytes = Encoding.UTF8.GetBytes(stored ?? string.Empty);

            if (computedBytes.Length != storedBytes.Length)
            {
                return false;
            }

            return CryptographicOperations.FixedTimeEquals(computedBytes, storedBytes);
        }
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
        /// <summary>
        /// Generates a random password satisfying RegisterationInfo.Password's complexity rule
        /// (lower+upper+digit+special char, 8+ length) so it can be used for auto-created accounts.
        /// </summary>
        public string PasswordGenerateComplex()
        {
            const string lower = "abcdefghijkmnpqrstuvwxyz";
            const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
            const string digits = "23456789";
            const string special = "#$^+=!*()@%&";
            const string all = lower + upper + digits + special;
            Random random = new Random();
            List<char> chars = new List<char>
            {
                lower[random.Next(lower.Length)],
                upper[random.Next(upper.Length)],
                digits[random.Next(digits.Length)],
                special[random.Next(special.Length)]
            };
            for (int i = chars.Count; i < 10; i++)
            {
                chars.Add(all[random.Next(all.Length)]);
            }
            for (int i = chars.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (chars[i], chars[j]) = (chars[j], chars[i]);
            }
            return new string(chars.ToArray());
        }
        public string PasswordGenerate()
        {
            int length = 8;
            StringBuilder str_build = new StringBuilder();
            Random random = new Random();
            char letter;
            for (int i = 0; i < length; i++)
            {
                double flt = random.NextDouble();
                int shift = Convert.ToInt32(Math.Floor(25 * flt));
                letter = Convert.ToChar(shift + 65);
                str_build.Append(letter);
            }
            return str_build.ToString();
        }
        public string GetLinkForgotPassword(ForgetPasswordInfo objForgetPasswordInfo)
        {
            EncryptionConfig objEncryptionConfig = GetEncryption();
            string encid = EncDecEngine.EncryptString(objForgetPasswordInfo.ForgotID.ToString(), objEncryptionConfig);
            string expiretime = EncDecEngine.EncryptString(objForgetPasswordInfo.ExpireTime.ToString(), objEncryptionConfig);
            string param = $"?fid={encid}&exp={expiretime}";
            return param;
        }
        public EncryptionConfig GetEncryption()
        {
            EncryptionConfig objEncryptionConfig = new GetAppSetting().GetEncryption();
            return objEncryptionConfig;
        }
        public string GetVerifyLink(Guid userID)
        {
            ForgetPasswordInfo forgetPasswordInfo = new();
            forgetPasswordInfo.ForgotID = userID;
            forgetPasswordInfo.ExpireTime = DateTime.UtcNow;
            string link ="/account/verifieduser"+ GetLinkForgotPassword(forgetPasswordInfo);
            return link;

        }
        public Guid GetForgotID(ResetPasswordLinkInfo objResetPasswordLink)
        {
            EncryptionConfig objEncryptionConfig = GetEncryption();
            Guid forgortID = Guid.Empty;
            bool isExipred = true;
            string decid = EncDecEngine.DecryptString(objResetPasswordLink.Fid, objEncryptionConfig);
            string expirettime = EncDecEngine.DecryptString(objResetPasswordLink.Exp, objEncryptionConfig);
            if (!string.IsNullOrEmpty(expirettime))
            {
                DateTime dt = DateTime.Parse(expirettime);
                if (dt.AddHours(3) > DateTime.UtcNow)
                {
                    isExipred = false;
                }
            }
            if (!string.IsNullOrEmpty(decid) && !isExipred)
            {
                forgortID = Guid.Parse(decid);
            }
            return forgortID;


        }
    }
}
