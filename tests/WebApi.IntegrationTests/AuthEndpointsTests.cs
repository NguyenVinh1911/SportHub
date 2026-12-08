using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using SportHub.Application.Features.Auth;
using SportHub.Application.Features.Auth.Commands.Login;
using SportHub.Application.Features.Auth.Commands.Logout;
using SportHub.Application.Features.Auth.Commands.RefreshToken;
using SportHub.Application.Features.Auth.Commands.Register;
using SportHub.Application.Features.Auth.Queries.GetCurrentUser;

namespace SportHub.WebApi.IntegrationTests;

public sealed class AuthEndpointsTests(CustomWebApplicationFactory factory)
    : IClassFixture<CustomWebApplicationFactory>
{
    [Fact]
    public async Task HealthLive_ReturnsHealthyOk()
    {
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/health/live");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task RegisterLoginRefreshMeAndLogout_FullLifecycle_Succeeds()
    {
        await factory.EnsureInitializedAsync();
        HttpClient client = factory.CreateClient();

        var registerRequest = new RegisterCommand(
            "Trần Minh Khôi",
            $"khoi.{Guid.NewGuid():N}@sporthub.vn",
            "0909888777",
            "SportHub123");

        HttpResponseMessage registerResponse = await client.PostAsJsonAsync("/api/v1/auth/register", registerRequest);
        registerResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        AuthResponse? registered = await registerResponse.Content.ReadFromJsonAsync<AuthResponse>();
        registered.Should().NotBeNull();
        registered!.User.Roles.Should().Contain("Customer");

        HttpResponseMessage loginResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginCommand(registerRequest.Email, registerRequest.Password));
        loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        AuthResponse? loggedIn = await loginResponse.Content.ReadFromJsonAsync<AuthResponse>();
        loggedIn.Should().NotBeNull();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", loggedIn!.AccessToken);

        HttpResponseMessage meResponse = await client.GetAsync("/api/v1/auth/me");
        meResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        CurrentUserDto? me = await meResponse.Content.ReadFromJsonAsync<CurrentUserDto>();
        me.Should().NotBeNull();
        me!.Email.Should().Be(registerRequest.Email);

        HttpResponseMessage refreshResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/refresh",
            new RefreshTokenCommand(loggedIn.RefreshToken));
        refreshResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        AuthResponse? refreshed = await refreshResponse.Content.ReadFromJsonAsync<AuthResponse>();
        refreshed.Should().NotBeNull();
        refreshed!.RefreshToken.Should().NotBe(loggedIn.RefreshToken);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", refreshed.AccessToken);

        HttpResponseMessage logoutResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/logout",
            new LogoutCommand(refreshed.RefreshToken));
        logoutResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        HttpResponseMessage reuseResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/refresh",
            new RefreshTokenCommand(refreshed.RefreshToken));
        reuseResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Register_InvalidInput_ReturnsBadRequestValidationProblemDetails()
    {
        await factory.EnsureInitializedAsync();
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterCommand(string.Empty, "bad-email", "123", "short"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        ValidationProblemDetails? problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        problem.Should().NotBeNull();
        problem!.Errors.Should().ContainKeys("fullName", "email", "phoneNumber", "password");
    }

    [Fact]
    public async Task Me_WithoutToken_ReturnsUnauthorized()
    {
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/api/v1/auth/me");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
