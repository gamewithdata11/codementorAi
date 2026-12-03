using CodeMentorAI.Controllers;
using CodeMentorAI.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Xunit;

namespace CodeMentorAI.Tests.Controllers
{
    public class StudentSkillsControllerTests
    {
        private AppDbContext CreateDbContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            return new AppDbContext(options);
        }

        [Fact]
        public async Task GetMySkills_ShouldReturnUnauthorized_WhenClaimIsInvalid()
        {
            using var context = CreateDbContext();

            var controller = new StudentSkillsController(context);

            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            };

            controller.HttpContext.User = new ClaimsPrincipal(
                new ClaimsIdentity(
                    new[]
                    {
                        new Claim(ClaimTypes.NameIdentifier, "invalid")
                    },
                    "Test"));

            var result = await controller.GetMySkills();

            Assert.IsType<UnauthorizedObjectResult>(result);
        }

        [Fact]
        public async Task GetMySkills_ShouldReturnOk_WhenClaimIsValid()
        {
            using var context = CreateDbContext();

            var controller = new StudentSkillsController(context);

            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            };

            controller.HttpContext.User = new ClaimsPrincipal(
                new ClaimsIdentity(
                    new[]
                    {
                        new Claim(ClaimTypes.NameIdentifier, "1")
                    },
                    "Test"));

            var result = await controller.GetMySkills();

            Assert.IsType<OkObjectResult>(result);
        }
        [Fact]
        public async Task GetMySkills_ShouldReturnUnauthorized_WhenClaimIsMissing()
        {
            using var context = CreateDbContext();

            var controller = new StudentSkillsController(context);

            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            };

            controller.HttpContext.User = new ClaimsPrincipal(
                new ClaimsIdentity());

            var result = await controller.GetMySkills();

            Assert.IsType<UnauthorizedObjectResult>(result);
        }
    }
}