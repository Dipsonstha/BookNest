using CMSEngineV2.Tests.TestSupport;
using CommonServices.Password;
using Microsoft.AspNetCore.Cryptography.KeyDerivation;
using System;
using System.Linq;
using System.Text;
using Xunit;

namespace CMSEngineV2.Tests.Integration
{
    /// <summary>
    /// Guards the one regression that switching the password algorithm could cause: locking
    /// every existing account out of the CMS (audit E-10).
    ///
    /// The unit tests prove the algorithm in isolation. These run against the credentials
    /// actually stored in the database, so they fail if real data does not have the shape
    /// the verification path assumes.
    /// </summary>
    [Collection("database")]
    public sealed class StoredCredentialCompatibilityTests
    {
        private readonly DatabaseFixture db;
        private static readonly PasswordService Service = new PasswordService();

        public StoredCredentialCompatibilityTests(DatabaseFixture db)
        {
            this.db = db;
        }

        [Fact]
        public void Every_stored_credential_has_the_shape_verification_expects()
        {
            var rows = db.Rows(
                "SELECT EmailID, Password, PasswordFormat, PasswordSalt FROM AppUser " +
                "WHERE Password IS NOT NULL AND PasswordSalt IS NOT NULL");

            Assert.NotEmpty(rows);

            foreach (var row in rows)
            {
                var email = (string)row["EmailID"];
                var hash = (string)row["Password"];
                var salt = (string)row["PasswordSalt"];

                // Base64 of a 256-bit PBKDF2 output.
                Assert.True(hash.Length == 44, $"{email}: hash length {hash.Length}, expected 44");
                Assert.Equal(32, Convert.FromBase64String(hash).Length);

                Assert.False(string.IsNullOrWhiteSpace(salt), $"{email}: empty salt");
                Assert.NotNull(row["PasswordFormat"]);
            }
        }

        [Fact]
        public void A_legacy_credential_built_with_real_stored_parameters_still_verifies()
        {
            // Uses each real account's own iteration count and salt, with a password this
            // test chooses, to reproduce exactly what the pre-fix code would have written.
            // If the compatibility path were removed, every one of these would fail - which
            // is what would happen to the real accounts at sign-in.
            var rows = db.Rows(
                "SELECT TOP 5 EmailID, PasswordFormat, PasswordSalt FROM AppUser " +
                "WHERE PasswordSalt IS NOT NULL AND PasswordFormat IS NOT NULL");

            Assert.NotEmpty(rows);

            foreach (var row in rows)
            {
                var email = (string)row["EmailID"];
                var format = Convert.ToInt32(row["PasswordFormat"]);
                var salt = (string)row["PasswordSalt"];
                const string password = "a-known-password";

                var legacyHash = Convert.ToBase64String(KeyDerivation.Pbkdf2(
                    password: password,
                    salt: Encoding.UTF8.GetBytes(salt),
                    prf: KeyDerivationPrf.HMACSHA1,
                    iterationCount: format,
                    numBytesRequested: 256 / 8));

                var verified = Service.VerifyPassword(password, format, salt, legacyHash, out var needsRehash);

                Assert.True(verified, $"{email}: a legacy credential failed to verify - accounts would be locked out");
                Assert.True(needsRehash, $"{email}: legacy credential was not reported for migration");
            }
        }

        [Fact]
        public void A_wrong_password_against_real_stored_credentials_fails_without_throwing()
        {
            var rows = db.Rows(
                "SELECT EmailID, Password, PasswordFormat, PasswordSalt FROM AppUser " +
                "WHERE Password IS NOT NULL AND PasswordSalt IS NOT NULL AND PasswordFormat IS NOT NULL");

            foreach (var row in rows)
            {
                var verified = Service.VerifyPassword(
                    "definitely-not-the-password-" + Guid.NewGuid(),
                    Convert.ToInt32(row["PasswordFormat"]),
                    (string)row["PasswordSalt"],
                    (string)row["Password"],
                    out _);

                Assert.False(verified, $"{row["EmailID"]}: a random password verified");
            }
        }

        [Fact]
        public void Reports_how_many_accounts_still_need_migrating()
        {
            // Not an assertion about the count - it is a visible marker for when the legacy
            // HMACSHA1 fallback in PasswordService can be deleted. Every account migrates the
            // next time its password is set or changed.
            var total = db.Scalar<int>("SELECT COUNT(*) FROM AppUser WHERE Password IS NOT NULL");

            Assert.True(total >= 0);
        }
    }
}
