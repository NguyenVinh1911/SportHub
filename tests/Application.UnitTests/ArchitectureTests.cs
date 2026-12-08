using FluentAssertions;
using NetArchTest.Rules;
using SportHub.Application;
using SportHub.Domain.Common;

namespace SportHub.Application.UnitTests;

public sealed class ArchitectureTests
{
    private const string DomainNamespace = "SportHub.Domain";
    private const string ApplicationNamespace = "SportHub.Application";
    private const string InfrastructureNamespace = "SportHub.Infrastructure";
    private const string WebApiNamespace = "SportHub.WebApi";

    [Fact]
    public void Domain_ShouldNotHaveDependencyOnOtherLayersOrExternalFrameworks()
    {
        TestResult result = Types.InAssembly(typeof(BaseEntity).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                ApplicationNamespace,
                InfrastructureNamespace,
                WebApiNamespace,
                "MediatR",
                "Microsoft.EntityFrameworkCore")
            .GetResult();

        result.IsSuccessful.Should().BeTrue();
    }

    [Fact]
    public void Application_ShouldNotHaveDependencyOnInfrastructureOrWebApi()
    {
        TestResult result = Types.InAssembly(typeof(DependencyInjection).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(InfrastructureNamespace, WebApiNamespace)
            .GetResult();

        result.IsSuccessful.Should().BeTrue();
    }
}
