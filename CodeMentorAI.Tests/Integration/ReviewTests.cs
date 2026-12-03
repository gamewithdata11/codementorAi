using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using CodeMentorAI.Models;
using Xunit;

namespace CodeMentorAI.Tests
{
    public class ReviewTests
    {
        // TEST 1: Default Feedback
        [Fact]
        public void Feedback_ShouldBeEmptyByDefault()
        {
            var review = new Review();

            Assert.Equal(string.Empty, review.Feedback);
        }

        // TEST 2: Default Strengths
        [Fact]
        public void Strengths_ShouldBeEmptyByDefault()
        {
            var review = new Review();

            Assert.Equal(string.Empty, review.Strengths);
        }

        // TEST 3: Default Improvements
        [Fact]
        public void Improvements_ShouldBeEmptyByDefault()
        {
            var review = new Review();

            Assert.Equal(string.Empty, review.Improvements);
        }

        // TEST 4: Default Score
        [Fact]
        public void Score_ShouldBeZeroByDefault()
        {
            var review = new Review();

            Assert.Equal(0, review.Score);
        }

        // TEST 5: ReviewedAt should be UTC
        [Fact]
        public void ReviewedAt_ShouldBeUtc()
        {
            var review = new Review();

            Assert.Equal(DateTimeKind.Utc, review.ReviewedAt.Kind);
        }

        // TEST 6: Submission navigation property
        [Fact]
        public void Submission_ShouldBeNullByDefault()
        {
            var review = new Review();

            Assert.Null(review.Submission);
        }

        // TEST 7: Properties should accept assigned values
        [Fact]
        public void Properties_ShouldAcceptAssignedValues()
        {
            var reviewedAt = DateTime.UtcNow;

            var review = new Review
            {
                ReviewId = 1,
                SubmissionId = 10,
                Score = 85,
                Feedback = "Good code",
                Strengths = "Clean logic",
                Improvements = "Add comments",
                ReviewedAt = reviewedAt
            };

            Assert.Equal(1, review.ReviewId);
            Assert.Equal(10, review.SubmissionId);
            Assert.Equal(85, review.Score);
            Assert.Equal("Good code", review.Feedback);
            Assert.Equal("Clean logic", review.Strengths);
            Assert.Equal("Add comments", review.Improvements);
            Assert.Equal(reviewedAt, review.ReviewedAt);
        }

        // TEST 8: Valid Review should pass validation
        [Fact]
        public void ValidReview_ShouldPassValidation()
        {
            var review = new Review
            {
                SubmissionId = 1,
                Feedback = "Good",
                Strengths = "Logic",
                Improvements = "Optimization"
            };

            var results = new List<ValidationResult>();
            var context = new ValidationContext(review);

            bool isValid = Validator.TryValidateObject(
                review, context, results, true);

            Assert.True(isValid);
            Assert.Empty(results);
        }

        // TEST 9: SubmissionId should accept assigned value
        [Fact]
        public void SubmissionId_ShouldAcceptAssignedValue()
        {
            var review = new Review
            {
                SubmissionId = 5
            };

            Assert.Equal(5, review.SubmissionId);
        }
    }
}
