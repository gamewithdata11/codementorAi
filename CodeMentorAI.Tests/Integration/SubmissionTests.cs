using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using CodeMentorAI.Models;
using Xunit;

namespace CodeMentorAI.Tests
{
    public class SubmissionTests
    {
        // TEST 1: Default Code
        [Fact]
        public void Code_ShouldBeEmptyByDefault()
        {
            var submission = new Submission();

            Assert.Equal(string.Empty, submission.Code);
        }

        // TEST 2: Default Language
        [Fact]
        public void Language_ShouldBeCSharpByDefault()
        {
            var submission = new Submission();

            Assert.Equal("C#", submission.Language);
        }

        // TEST 3: Default Topic
        [Fact]
        public void Topic_ShouldBeEmptyByDefault()
        {
            var submission = new Submission();

            Assert.Equal(string.Empty, submission.Topic);
        }

        // TEST 4: SubmittedAt should be UTC
        [Fact]
        public void SubmittedAt_ShouldBeUtc()
        {
            var submission = new Submission();

            Assert.Equal(DateTimeKind.Utc, submission.SubmittedAt.Kind);
        }

        // TEST 5: Student navigation property
        [Fact]
        public void Student_ShouldBeNullByDefault()
        {
            var submission = new Submission();

            Assert.Null(submission.Student);
        }

        // TEST 6: Properties should accept assigned values
        [Fact]
        public void Properties_ShouldAcceptAssignedValues()
        {
            var submittedAt = DateTime.UtcNow;

            var submission = new Submission
            {
                SubmissionId = 1,
                StudentId = 10,
                Code = "Console.WriteLine(\"Hello\");",
                Language = "C#",
                Topic = "Basics",
                SubmittedAt = submittedAt
            };

            Assert.Equal(1, submission.SubmissionId);
            Assert.Equal(10, submission.StudentId);
            Assert.Equal("Console.WriteLine(\"Hello\");", submission.Code);
            Assert.Equal("C#", submission.Language);
            Assert.Equal("Basics", submission.Topic);
            Assert.Equal(submittedAt, submission.SubmittedAt);
        }

        // TEST 7: Valid submission should pass validation
        [Fact]
        public void ValidSubmission_ShouldPassValidation()
        {
            var submission = new Submission
            {
                StudentId = 1,
                Code = "print('Hello')",
                Language = "Python"
            };

            var results = new List<ValidationResult>();
            var context = new ValidationContext(submission);

            bool isValid = Validator.TryValidateObject(
                submission, context, results, true);

            Assert.True(isValid);
            Assert.Empty(results);
        }

        // TEST 8: Empty Code should fail validation
        [Fact]
        public void EmptyCode_ShouldFailValidation()
        {
            var submission = new Submission
            {
                StudentId = 1,
                Code = "",
                Language = "Python"
            };

            var results = new List<ValidationResult>();
            var context = new ValidationContext(submission);

            bool isValid = Validator.TryValidateObject(
                submission, context, results, true);

            Assert.False(isValid);
        }

        // TEST 9: Language should accept assigned value
        [Fact]
        public void Language_ShouldAcceptAssignedValue()
        {
            var submission = new Submission
            {
                Language = "Java"
            };

            Assert.Equal("Java", submission.Language);
        }
    }
}