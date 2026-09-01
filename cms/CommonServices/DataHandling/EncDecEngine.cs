using Microsoft.AspNetCore.Cryptography.KeyDerivation;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace CommonServices.DataHandling
{
    /// <summary>
    /// Symmetric encryption for the values embedded in password-reset and account-verification
    /// links, and the password hashing primitive.
    /// </summary>
    /// <remarks>
    /// <para><b>What this replaced, and why (audit E-07).</b> The previous implementation
    /// declared <c>string EncryptionKey = "abc123"</c> inside the method and ignored the
    /// <see cref="EncryptionConfig"/> it was handed. Because these tokens are what
    /// <c>/account/passwordrequest</c> and <c>/account/verifieduser</c> trust to identify a
    /// user, anyone able to read the source - it is committed - could mint a reset link for
    /// any account. That is account takeover, not a hardening nicety.</para>
    ///
    /// <para>Four further weaknesses came with it:</para>
    /// <list type="bullet">
    /// <item>The key and the IV were both derived from one fixed passphrase and a fixed salt,
    /// so the IV never varied and identical plaintext always produced identical ciphertext.</item>
    /// <item>AES-CBC with no authentication tag is malleable: ciphertext can be altered in
    /// flight and the application would decrypt the result and act on it.</item>
    /// <item>The key derivation used <c>Rfc2898DeriveBytes</c>'s default of 1,000 iterations
    /// of HMAC-SHA1.</item>
    /// <item>Ciphertext was standard base64 spliced straight into a query string, so a lost
    /// <c>+</c> had to be patched up on the way back in with a <c>Replace(" ", "+")</c>.</item>
    /// </list>
    ///
    /// <para><b>What it does now.</b> The key comes from configuration and is required.
    /// Encryption is AES-GCM, which authenticates as well as encrypts, with a fresh random
    /// nonce per operation. Output is base64url, so it survives a query string untouched.
    /// Key derivation is PBKDF2-HMACSHA256 at 210,000 iterations, cached per configuration
    /// so the cost is paid once rather than per request.</para>
    ///
    /// <para><b>Compatibility.</b> Tokens issued by the previous implementation cannot be
    /// read by this one. They expire in three hours; anyone mid-reset requests a new link.</para>
    /// </remarks>
    public class EncDecEngine
    {
        private const int NonceSize = 12;   // 96-bit nonce, the size AES-GCM is defined for
        private const int TagSize = 16;   // 128-bit authentication tag
        private const int KeySize = 32;   // AES-256
        private const int DefaultIterations = 210_000;
        private const int MinimumPassPhraseLength = 16;

        private static readonly ConcurrentDictionary<string, byte[]> DerivedKeys =
            new ConcurrentDictionary<string, byte[]>(StringComparer.Ordinal);

        /// <summary>
        /// Encrypts <paramref name="clearText"/> and returns a base64url token safe to place
        /// in a URL.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// The encryption key is missing or too short. Failing here is deliberate: the
        /// alternative is issuing tokens anyone can forge.
        /// </exception>
        public static string EncryptString(string clearText, EncryptionConfig ObjEncryptionConfig)
        {
            if (clearText == null)
            {
                throw new ArgumentNullException(nameof(clearText));
            }

            byte[] key = ResolveKey(ObjEncryptionConfig);
            byte[] plaintext = Encoding.UTF8.GetBytes(clearText);

            byte[] nonce = new byte[NonceSize];
            RandomNumberGenerator.Fill(nonce);

            byte[] ciphertext = new byte[plaintext.Length];
            byte[] tag = new byte[TagSize];

            using (var aes = new AesGcm(key, TagSize))
            {
                aes.Encrypt(nonce, plaintext, ciphertext, tag);
            }

            // nonce || tag || ciphertext
            byte[] output = new byte[NonceSize + TagSize + ciphertext.Length];
            Buffer.BlockCopy(nonce, 0, output, 0, NonceSize);
            Buffer.BlockCopy(tag, 0, output, NonceSize, TagSize);
            Buffer.BlockCopy(ciphertext, 0, output, NonceSize + TagSize, ciphertext.Length);

            return ToBase64Url(output);
        }

        /// <summary>
        /// Decrypts a token produced by <see cref="EncryptString"/>, or returns <c>null</c> if
        /// the token is malformed, truncated, tampered with, or encrypted under another key.
        /// </summary>
        /// <remarks>
        /// Returning null rather than throwing preserves the behaviour callers already relied
        /// on: <c>PasswordService.GetForgotID</c> treats a null as an expired link.
        /// </remarks>
        public static string DecryptString(string cipherText, EncryptionConfig ObjEncryptionConfig)
        {
            if (string.IsNullOrWhiteSpace(cipherText))
            {
                return null;
            }

            try
            {
                byte[] key = ResolveKey(ObjEncryptionConfig);
                byte[] input = FromBase64Url(cipherText);

                if (input.Length < NonceSize + TagSize)
                {
                    return null;
                }

                byte[] nonce = new byte[NonceSize];
                byte[] tag = new byte[TagSize];
                byte[] ciphertext = new byte[input.Length - NonceSize - TagSize];

                Buffer.BlockCopy(input, 0, nonce, 0, NonceSize);
                Buffer.BlockCopy(input, NonceSize, tag, 0, TagSize);
                Buffer.BlockCopy(input, NonceSize + TagSize, ciphertext, 0, ciphertext.Length);

                byte[] plaintext = new byte[ciphertext.Length];
                using (var aes = new AesGcm(key, TagSize))
                {
                    // Throws CryptographicException if the tag does not verify, which is
                    // exactly what makes this tamper-evident.
                    aes.Decrypt(nonce, ciphertext, tag, plaintext);
                }

                return Encoding.UTF8.GetString(plaintext);
            }
            catch (CryptographicException)
            {
                return null;
            }
            catch (FormatException)
            {
                return null;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        private static byte[] ResolveKey(EncryptionConfig config)
        {
            string passPhrase = config?.PassPhrase;
            if (string.IsNullOrWhiteSpace(passPhrase) || passPhrase.Trim().Length < MinimumPassPhraseLength)
            {
                throw new InvalidOperationException(
                    "EncryptionConfig:PassPhrase is not configured, or is shorter than " +
                    MinimumPassPhraseLength + " characters. Password-reset and account-verification " +
                    "links are signed with this key; without a strong secret they can be forged. " +
                    "Set it via environment variable EncryptionConfig__PassPhrase or user-secrets.");
            }

            string salt = string.IsNullOrWhiteSpace(config.SaltValue)
                ? throw new InvalidOperationException(
                    "EncryptionConfig:SaltValue is not configured. Set a value unique to this deployment.")
                : config.SaltValue;

            int iterations = DefaultIterations;
            if (!string.IsNullOrWhiteSpace(config.PasswordIterations) &&
                int.TryParse(config.PasswordIterations, out int configured) &&
                configured >= 100_000)
            {
                iterations = configured;
            }

            // Deriving costs ~100ms by design, so it is cached. The cache key includes every
            // input, so rotating the passphrase produces a different key with no restart.
            string cacheKey = passPhrase + "" + salt + "" + iterations.ToString();
            return DerivedKeys.GetOrAdd(cacheKey, _ => KeyDerivation.Pbkdf2(
                password: passPhrase,
                salt: Encoding.UTF8.GetBytes(salt),
                prf: KeyDerivationPrf.HMACSHA256,
                iterationCount: iterations,
                numBytesRequested: KeySize));
        }

        private static string ToBase64Url(byte[] value) =>
            Convert.ToBase64String(value).Replace('+', '-').Replace('/', '_').TrimEnd('=');

        private static byte[] FromBase64Url(string value)
        {
            string padded = value.Replace('-', '+').Replace('_', '/');
            switch (padded.Length % 4)
            {
                case 2: padded += "=="; break;
                case 3: padded += "="; break;
                case 1: throw new FormatException("Malformed base64url token.");
            }
            return Convert.FromBase64String(padded);
        }

        /// <summary>
        /// PBKDF2 password hash. See <c>PasswordService</c> for the algorithm-agility rules
        /// that decide which PRF is used for a given stored credential.
        /// </summary>
        internal static string HashedString(string password, int iterations, string saltvalue)
        {
            return HashedString(password, iterations, saltvalue, KeyDerivationPrf.HMACSHA256);
        }

        internal static string HashedString(string password, int iterations, string saltvalue, KeyDerivationPrf prf)
        {
            var saltConverted = Encoding.UTF8.GetBytes(saltvalue);
            string hashed = Convert.ToBase64String(KeyDerivation.Pbkdf2(
                password: password,
                salt: saltConverted,
                prf: prf,
                iterationCount: iterations,
                numBytesRequested: 256 / 8));
            return hashed;
        }
    }
}
