using CommonServices.DataHandling;
using System;
using Xunit;

namespace CMSEngineV2.Tests.Unit
{
    /// <summary>
    /// Token encryption (audit E-07).
    ///
    /// These values identify a user to /account/passwordrequest and /account/verifieduser,
    /// so forging one is account takeover. The previous implementation used a hardcoded
    /// "abc123" key held in committed source, ignored the EncryptionConfig it was passed,
    /// derived a fixed IV so identical input gave identical output, and used unauthenticated
    /// AES-CBC. Each of those is pinned closed below.
    /// </summary>
    public sealed class EncDecEngineTests
    {
        private static EncryptionConfig Config(string passPhrase = null, string salt = null) =>
            new EncryptionConfig
            {
                PassPhrase = passPhrase ?? "a-test-pass-phrase-of-sufficient-length",
                SaltValue = salt ?? "a-test-salt-value",
                // Kept low so the suite stays fast; production reads 210,000 from configuration.
                PasswordIterations = "100000",
            };

        [Fact]
        public void Round_trips_a_value()
        {
            var config = Config();
            var original = Guid.NewGuid().ToString();

            var token = EncDecEngine.EncryptString(original, config);

            Assert.Equal(original, EncDecEngine.DecryptString(token, config));
        }

        [Fact]
        public void Encrypting_the_same_value_twice_produces_different_tokens()
        {
            // The old implementation derived the IV from the passphrase, so this was false
            // and identical plaintext was recognisable from the ciphertext alone.
            var config = Config();

            var first = EncDecEngine.EncryptString("the-same-value", config);
            var second = EncDecEngine.EncryptString("the-same-value", config);

            Assert.NotEqual(first, second);
            Assert.Equal("the-same-value", EncDecEngine.DecryptString(first, config));
            Assert.Equal("the-same-value", EncDecEngine.DecryptString(second, config));
        }

        [Fact]
        public void A_token_cannot_be_read_with_a_different_key()
        {
            // The point of E-07: the key is configuration, not a constant in the source.
            var token = EncDecEngine.EncryptString("secret", Config("pass-phrase-number-one-long-enough"));

            Assert.Null(EncDecEngine.DecryptString(token, Config("pass-phrase-number-two-long-enough")));
        }

        [Fact]
        public void A_token_cannot_be_read_with_a_different_salt()
        {
            var token = EncDecEngine.EncryptString("secret", Config(salt: "salt-one"));

            Assert.Null(EncDecEngine.DecryptString(token, Config(salt: "salt-two")));
        }

        [Fact]
        public void A_tampered_token_is_rejected_rather_than_decrypted()
        {
            // AES-GCM authenticates. Under the old unauthenticated CBC this alteration would
            // have decrypted to something, and the caller would have acted on it.
            var config = Config();
            var token = EncDecEngine.EncryptString(Guid.NewGuid().ToString(), config);

            // Alter a character inside the nonce, which occupies the first 12 bytes and so
            // the first 16 base64url characters. Trailing characters are a poor choice: when
            // padding has been trimmed they carry unused low bits, so changing one can decode
            // to the very same bytes.
            var chars = token.ToCharArray();
            chars[4] = chars[4] == 'A' ? 'B' : 'A';
            var tampered = new string(chars);

            Assert.NotEqual(token, tampered);
            Assert.Null(EncDecEngine.DecryptString(tampered, config));
        }

        [Fact]
        public void A_truncated_token_is_rejected()
        {
            var config = Config();
            var token = EncDecEngine.EncryptString("value", config);

            Assert.Null(EncDecEngine.DecryptString(token.Substring(0, token.Length / 2), config));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("not-a-real-token")]
        public void Malformed_input_returns_null_rather_than_throwing(string input)
        {
            Assert.Null(EncDecEngine.DecryptString(input, Config()));
        }

        [Fact]
        public void Refuses_to_encrypt_when_no_key_is_configured()
        {
            // Fail loudly. Issuing forgeable reset links silently is the worse outcome.
            var noKey = new EncryptionConfig { SaltValue = "salt" };

            var error = Assert.Throws<InvalidOperationException>(
                () => EncDecEngine.EncryptString("value", noKey));

            Assert.Contains("PassPhrase", error.Message);
        }

        [Fact]
        public void Refuses_to_encrypt_when_the_key_is_too_short_to_be_meaningful()
        {
            // "abc123", the old hardcoded key, is exactly the shape this rejects.
            var weak = new EncryptionConfig { PassPhrase = "abc123", SaltValue = "salt" };

            Assert.Throws<InvalidOperationException>(() => EncDecEngine.EncryptString("value", weak));
        }

        [Fact]
        public void Refuses_to_encrypt_when_no_salt_is_configured()
        {
            var noSalt = new EncryptionConfig { PassPhrase = "a-pass-phrase-long-enough-to-pass" };

            var error = Assert.Throws<InvalidOperationException>(
                () => EncDecEngine.EncryptString("value", noSalt));

            Assert.Contains("SaltValue", error.Message);
        }

        [Fact]
        public void Tokens_are_url_safe()
        {
            // These are spliced into a query string as ?fid=...&exp=... without encoding.
            // Standard base64 would emit + / and =, and the old code patched the damage up
            // afterwards with Replace(" ", "+").
            var config = Config();

            for (var i = 0; i < 50; i++)
            {
                var token = EncDecEngine.EncryptString(Guid.NewGuid().ToString(), config);

                Assert.DoesNotContain('+', token);
                Assert.DoesNotContain('/', token);
                Assert.DoesNotContain('=', token);
                Assert.Equal(token, Uri.EscapeDataString(token));
            }
        }

        [Fact]
        public void Handles_unicode_content()
        {
            var config = Config();
            const string original = "user+tag@example.com çåñ नमस्ते";

            var token = EncDecEngine.EncryptString(original, config);

            Assert.Equal(original, EncDecEngine.DecryptString(token, config));
        }
    }
}
