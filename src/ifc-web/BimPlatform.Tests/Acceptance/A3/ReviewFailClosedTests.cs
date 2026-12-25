using System.Net;
using System.Reflection;
using BimPlatform.Tests.Acceptance.A3.Probe;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>Rule 19 for a later endpoint whose route covers the project addresses without spelling them literally.</summary>
[Collection(A3Collection.Name)]
public sealed class ReviewFailClosedTests(ProjectServer server)
{
    [Theory, Trait("Rule", "A3.19")]
    [InlineData("review-version")]
    [InlineData("review-area")]
    public async Task A3_19_Undeclared_endpoint_with_a_parameter_in_the_prefix_does_not_run(string tail)
    {
        var project = await (await server.CastAsync()).CreateProjectAsync();
        var token = (await server.Accounts.IssueTokenAsync(await server.Accounts.CreateAccountAsync())).Token;
        await using var original = new UndeclaredServer(server.App);
        await using var probe = original.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddMvcCore().ConfigureApplicationPartManager(parts => parts.ApplicationParts.Add(new ReviewPart()))));
        using var outsider = new ApiCaller(probe.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false,
        }));
        outsider.Client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", "Bearer " + token);

        var response = await outsider.GetAsync(ProjectCalls.PathOf(project.ProjectId, "/" + tail));

        response.Status.Should().BeOneOf([HttpStatusCode.Forbidden, HttpStatusCode.NotFound], "{0}", response);
    }

    private sealed class ReviewPart : ApplicationPart, IApplicationPartTypeProvider
    {
        public override string Name => nameof(ReviewPart);
        public IEnumerable<TypeInfo> Types => [typeof(ReviewUndeclaredController).GetTypeInfo()];
    }
}

/// <summary>Silent about the right it needs, like <see cref="UndeclaredController"/>.</summary>
[ApiController]
public sealed class ReviewUndeclaredController : ControllerBase
{
    [HttpGet("api/v{version:int}/projects/{projectId:guid}/review-version")]
    [HttpGet("api/v1/{area}/{projectId:guid}/review-area")]
    public IActionResult Run(Guid projectId) => Ok(new { projectId, secret = "project data" });
}
