using CodeMentorAI.Tests.Integration;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CodeMentorAI.Tests
{
    public class ProgramBranchCoverageTests
    {
        [Fact]
        public void ApiExplorer_ShouldResolve()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            // Act
            var provider = factory.Services
                .GetRequiredService<IApiDescriptionGroupCollectionProvider>();

            var groups = provider.ApiDescriptionGroups;

            // Assert
            Assert.NotNull(groups);
            Assert.NotNull(groups.Items);
        }
    }
}