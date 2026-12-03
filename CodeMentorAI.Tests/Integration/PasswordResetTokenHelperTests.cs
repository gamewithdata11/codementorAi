using CodeMentorAI.Services;
using Xunit;

namespace CodeMentorAI.Tests
{
    public class PasswordResetTokenHelperTests
    {
        // TEST 1: Token should be generated
        [Fact]
        public void GenerateToken_ShouldReturnToken()
        {
            string token = PasswordResetTokenHelper.GenerateToken();

            Assert.NotNull(token);
            Assert.NotEmpty(token);
        }

        // TEST 2: Token should be URL-safe
        [Fact]
        public void GenerateToken_ShouldBeUrlSafe()
        {
            string token = PasswordResetTokenHelper.GenerateToken();

            Assert.DoesNotContain("+", token);
            Assert.DoesNotContain("/", token);
            Assert.DoesNotContain("=", token);
        }

        // TEST 3: Token should have expected length
        [Fact]
        public void GenerateToken_ShouldHave43Characters()
        {
            string token = PasswordResetTokenHelper.GenerateToken();

            Assert.Equal(43, token.Length);
        }

        // TEST 4: Tokens should be unique
        [Fact]
        public void GenerateToken_ShouldGenerateDifferentTokens()
        {
            string token1 = PasswordResetTokenHelper.GenerateToken();
            string token2 = PasswordResetTokenHelper.GenerateToken();

            Assert.NotEqual(token1, token2);
        }

        // TEST 5: Hash should match expected SHA256 value
        [Fact]
        public void HashToken_ShouldReturnExpectedHash()
        {
            string hash = PasswordResetTokenHelper.HashToken("hello");

            Assert.Equal(
                "2CF24DBA5FB0A30E26E83B2AC5B9E29E1B161E5C1FA7425E73043362938B9824",
                hash);
        }

        // TEST 6: Hash should be 64 characters
        [Fact]
        public void HashToken_ShouldHave64Characters()
        {
            string hash = PasswordResetTokenHelper.HashToken("test");

            Assert.Equal(64, hash.Length);
        }

        // TEST 7: Same input should produce same hash
        [Fact]
        public void HashToken_ShouldBeDeterministic()
        {
            string hash1 = PasswordResetTokenHelper.HashToken("mytoken");
            string hash2 = PasswordResetTokenHelper.HashToken("mytoken");

            Assert.Equal(hash1, hash2);
        }

        // TEST 8: Different inputs should produce different hashes
        [Fact]
        public void HashToken_ShouldProduceDifferentHashesForDifferentInputs()
        {
            string hash1 = PasswordResetTokenHelper.HashToken("token1");
            string hash2 = PasswordResetTokenHelper.HashToken("token2");

            Assert.NotEqual(hash1, hash2);
        }
    }
}