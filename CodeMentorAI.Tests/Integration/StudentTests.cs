using System;
using System.ComponentModel.DataAnnotations;
using CodeMentorAI.Models;
using Xunit;

namespace CodeMentorAI.Tests
{
    public class StudentTests
    {
        // TEST 1: Default FullName
        [Fact]
        public void FullName_ShouldBeEmptyByDefault()
        {
            var student = new Student();

            Assert.Equal(string.Empty, student.FullName);
        }

        // TEST 2: Default Email
        [Fact]
        public void Email_ShouldBeEmptyByDefault()
        {
            var student = new Student();

            Assert.Equal(string.Empty, student.Email);
        }

        // TEST 3: Default PasswordHash
        [Fact]
        public void PasswordHash_ShouldBeEmptyByDefault()
        {
            var student = new Student();

            Assert.Equal(string.Empty, student.PasswordHash);
        }

        // TEST 4: EmailVerified should be false
        [Fact]
        public void IsEmailVerified_ShouldBeFalseByDefault()
        {
            var student = new Student();

            Assert.False(student.IsEmailVerified);
        }

        // TEST 5: CreatedAt should be UTC
        [Fact]
        public void CreatedAt_ShouldBeUtc()
        {
            var student = new Student();

            Assert.Equal(DateTimeKind.Utc, student.CreatedAt.Kind);
        }

        // TEST 6: Verification properties should be null
        [Fact]
        public void VerificationProperties_ShouldBeNullByDefault()
        {
            var student = new Student();

            Assert.Null(student.EmailVerificationTokenHash);
            Assert.Null(student.EmailVerificationTokenExpiresAt);
        }

        // TEST 7: Properties should accept assigned values
        [Fact]
        public void Properties_ShouldAcceptAssignedValues()
        {
            var expiry = DateTime.UtcNow.AddHours(1);

            var student = new Student
            {
                StudentId = 1,
                FullName = "Test Student",
                Email = "test@example.com",
                PasswordHash = "hashed-password",
                IsEmailVerified = true,
                EmailVerificationTokenHash = "hashed-token",
                EmailVerificationTokenExpiresAt = expiry
            };

            Assert.Equal(1, student.StudentId);
            Assert.Equal("Test Student", student.FullName);
            Assert.Equal("test@example.com", student.Email);
            Assert.Equal("hashed-password", student.PasswordHash);
            Assert.True(student.IsEmailVerified);
            Assert.Equal("hashed-token", student.EmailVerificationTokenHash);
            Assert.Equal(expiry, student.EmailVerificationTokenExpiresAt);
        }

        // TEST 8: Valid student should pass validation
        [Fact]
        public void ValidStudent_ShouldPassValidation()
        {
            var student = new Student
            {
                FullName = "Test Student",
                Email = "test@example.com",
                PasswordHash = "hashed-password"
            };

            var results = new System.Collections.Generic.List<ValidationResult>();
            var context = new ValidationContext(student);

            bool isValid = Validator.TryValidateObject(
                student, context, results, true);

            Assert.True(isValid);
            Assert.Empty(results);
        }

        // TEST 9: FullName exceeding 100 characters should fail
        [Fact]
        public void FullNameExceeding100Characters_ShouldFailValidation()
        {
            var student = new Student
            {
                FullName = new string('A', 101),
                Email = "test@example.com",
                PasswordHash = "hashed-password"
            };

            var results = new System.Collections.Generic.List<ValidationResult>();
            var context = new ValidationContext(student);

            bool isValid = Validator.TryValidateObject(
                student, context, results, true);

            Assert.False(isValid);
        }

        // TEST 10: Invalid email should fail validation
        [Fact]
        public void InvalidEmail_ShouldFailValidation()
        {
            var student = new Student
            {
                FullName = "Test Student",
                Email = "invalid-email",
                PasswordHash = "hashed-password"
            };

            var results = new System.Collections.Generic.List<ValidationResult>();
            var context = new ValidationContext(student);

            bool isValid = Validator.TryValidateObject(
                student, context, results, true);

            Assert.False(isValid);
        }
    }
}