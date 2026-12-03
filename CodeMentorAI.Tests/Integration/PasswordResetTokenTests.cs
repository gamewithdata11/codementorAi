
using System;
using CodeMentorAI.Models;
using Xunit;

namespace CodeMentorAI.Tests
{
    public class PasswordResetTokenTests
    {
        // TEST 1: Default TokenHash
        [Fact]
        public void TokenHash_ShouldBeEmptyByDefault()
        {
            var token = new PasswordResetToken();

            Assert.Equal(string.Empty, token.TokenHash);
        }

        // TEST 2: Default IsUsed
        [Fact]
        public void IsUsed_ShouldBeFalseByDefault()
        {
            var token = new PasswordResetToken();

            Assert.False(token.IsUsed);
        }

        // TEST 3: CreatedAt should be UTC
        [Fact]
        public void CreatedAt_ShouldBeSetInUtc()
        {
            var token = new PasswordResetToken();

            Assert.Equal(DateTimeKind.Utc, token.CreatedAt.Kind);
        }

        // TEST 4: Properties should accept values
        [Fact]
        public void Properties_ShouldAcceptAssignedValues()
        {
            var token = new PasswordResetToken
            {
                Id = 1,
                StudentId = 10,
                TokenHash = "hashed-token",
                ExpiresAt = DateTime.UtcNow.AddHours(1),
                IsUsed = true
            };

            Assert.Equal(1, token.Id);
            Assert.Equal(10, token.StudentId);
            Assert.Equal("hashed-token", token.TokenHash);
            Assert.True(token.IsUsed);
        }

        // TEST 5: Student navigation property
        [Fact]
        public void Student_ShouldBeNullByDefault()
        {
            var token = new PasswordResetToken();

            Assert.Null(token.Student);
        }

        // TEST 6: ExpiresAt should accept assigned date
        [Fact]
        public void ExpiresAt_ShouldAcceptAssignedDate()
        {
            var expectedDate = DateTime.UtcNow.AddHours(2);

            var token = new PasswordResetToken
            {
                ExpiresAt = expectedDate
            };

            Assert.Equal(expectedDate, token.ExpiresAt);
        }
    }
}