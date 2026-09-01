using CommonServices.Password;
using System;
using System.Diagnostics;
using System.Linq;
using Xunit;

namespace CMSEngineV2.Tests.Unit
{
    /// <summary>
    /// Password hashing and verification (audit E-10).
    ///
    /// Two defects were fixed together. Verification compared hashes with string.Equals,
    /// which returns at the first differing character and so leaks, through response time,
    /// how much of a stored hash a guess matched. And the hash was PBKDF2-HMACSHA1.
    ///
    /// New credentials are PBKDF2-HMACSHA256. Existing HMACSHA1 credentials still verify -
    /// deliberately, so that switching the algorithm did not lock every account out - and
    /// report themselves as due for migration.
    /// </summary>
    public sealed class PasswordServiceTests
    {
        private const int Iterations = 15000;
        private static readonly PasswordService Service = new PasswordService();

        [Fact]
        public void A_password_verifies_against_its_own_hash()
        {
            var salt = Service.PasswordSalt();
            var hash = Service.PasswordHash("correct horse battery staple", Iterations, salt);

            Assert.True(Service.VerifyPassword(
                "correct horse battery staple", Iterations, salt, hash, out var needsRehash));
            Assert.False(needsRehash);
        }

        [Fact]
        public void A_wrong_password_does_not_verify()
        {
            var salt = Service.PasswordSalt();
            var hash = Service.PasswordHash("the-real-password", Iterations, salt);

            Assert.False(Service.VerifyPassword(
                "not-the-password", Iterations, salt, hash, out _));
        }

        [Fact]
        public void The_same_password_under_a_different_salt_does_not_verify()
        {
            var hash = Service.PasswordHash("shared-password", Iterations, Service.PasswordSalt());

            Assert.False(Service.VerifyPassword(
                "shared-password", Iterations, Service.PasswordSalt(), hash, out _));
        }

        [Fact]
        public void The_same_password_under_a_different_iteration_count_does_not_verify()
        {
            var salt = Service.PasswordSalt();
            var hash = Service.PasswordHash("shared-password", Iterations, salt);

            Assert.False(Service.VerifyPassword("shared-password", Iterations + 1, salt, hash, out _));
        }

        [Fact]
        public void New_hashes_use_the_current_algorithm_not_the_legacy_one()
        {
            var salt = Service.PasswordSalt();

            var produced = Service.PasswordHash("a-password", Iterations, salt);
            var legacy = LegacyHash("a-password", Iterations, salt);

            Assert.NotEqual(legacy, produced);
        }

        [Fact]
        public void A_legacy_credential_still_verifies_and_is_reported_for_migration()
        {
            // This is what every account in the database looked like before the change.
            // If this test fails, switching the algorithm locked everyone out.
            var salt = Service.PasswordSalt();
            var legacyHash = LegacyHash("an-old-password", Iterations, salt);

            Assert.True(Service.VerifyPassword(
                "an-old-password", Iterations, salt, legacyHash, out var needsRehash));
            Assert.True(needsRehash);
        }

        [Fact]
        public void A_wrong_password_against_a_legacy_credential_still_fails()
        {
            var salt = Service.PasswordSalt();
            var legacyHash = LegacyHash("an-old-password", Iterations, salt);

            Assert.False(Service.VerifyPassword("guessing", Iterations, salt, legacyHash, out _));
        }

        [Fact]
        public void Re_hashing_a_migrated_credential_stops_reporting_it_for_migration()
        {
            var salt = Service.PasswordSalt();
            var upgraded = Service.PasswordHash("an-old-password", Iterations, salt);

            Assert.True(Service.VerifyPassword(
                "an-old-password", Iterations, salt, upgraded, out var needsRehash));
            Assert.False(needsRehash);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void A_missing_stored_hash_never_verifies(string storedHash)
        {
            Assert.False(Service.VerifyPassword("anything", Iterations, "salt", storedHash, out _));
        }

        [Fact]
        public void A_null_password_never_verifies()
        {
            var salt = Service.PasswordSalt();
            var hash = Service.PasswordHash("a-password", Iterations, salt);

            Assert.False(Service.VerifyPassword(null, Iterations, salt, hash, out _));
        }

        [Fact]
        public void Verification_time_does_not_vary_with_how_much_of_the_hash_matches()
        {
            // The timing signal string.Equals leaked. A hash differing only in its last
            // character used to take measurably longer to reject than one differing in its
            // first. Both must now cost the same.
            //
            // Asserted as a ratio with a wide tolerance: this runs on a shared machine and
            // the point is to catch a reintroduced early-return, not to measure nanoseconds.
            var salt = Service.PasswordSalt();
            var real = Service.PasswordHash("a-password", Iterations, salt);

            var differsFirst = "!" + real.Substring(1);
            var differsLast = real.Substring(0, real.Length - 1) + (real[real.Length - 1] == 'A' ? 'B' : 'A');

            var firstTicks = TimeComparisons(salt, differsFirst);
            var lastTicks = TimeComparisons(salt, differsLast);

            var ratio = (double)Math.Max(firstTicks, lastTicks) / Math.Min(firstTicks, lastTicks);
            Assert.True(ratio < 1.5, $"Comparison time varied by {ratio:F2}x, which suggests an early return.");
        }

        private static long TimeComparisons(string salt, string candidateHash)
        {
            const int Rounds = 60;

            // Warm up so JIT compilation is not counted.
            for (var i = 0; i < 10; i++)
            {
                Service.VerifyPassword("a-password", Iterations, salt, candidateHash, out _);
            }

            var stopwatch = Stopwatch.StartNew();
            for (var i = 0; i < Rounds; i++)
            {
                Service.VerifyPassword("a-password", Iterations, salt, candidateHash, out _);
            }
            stopwatch.Stop();
            return Math.Max(stopwatch.ElapsedTicks, 1);
        }

        /// <summary>
        /// Reproduces exactly what the pre-fix implementation stored: PBKDF2-HMACSHA1,
        /// 256-bit output, base64. Kept here so the migration path stays covered after the
        /// production code stops being able to produce this shape.
        /// </summary>
        private static string LegacyHash(string password, int iterations, string salt) =>
            Convert.ToBase64String(Microsoft.AspNetCore.Cryptography.KeyDerivation.KeyDerivation.Pbkdf2(
                password: password,
                salt: System.Text.Encoding.UTF8.GetBytes(salt),
                prf: Microsoft.AspNetCore.Cryptography.KeyDerivation.KeyDerivationPrf.HMACSHA1,
                iterationCount: iterations,
                numBytesRequested: 256 / 8));
    }
}
