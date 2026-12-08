using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SportHub.Infrastructure.Persistence;
using SportHub.Infrastructure.Persistence.Interceptors;

namespace SportHub.WebApi.IntegrationTests;

public sealed class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"SportHub_Test_{Guid.NewGuid():N}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, configBuilder) =>
        {
            configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = string.Empty,
                ["Jwt:Issuer"] = "SportHub.Test",
                ["Jwt:Audience"] = "SportHub.Test.Client",
                ["Jwt:SecretKey"] = "ThisIsATestOnlyJwtSigningKeyWithAtLeast32Chars!",
                ["Jwt:AccessTokenMinutes"] = "30",
                ["Jwt:RefreshTokenDays"] = "7",
                ["Database:AutoMigrateOnStartup"] = "false",
                ["SeedDevData:Enabled"] = "false"
            });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
            services.RemoveAll<ApplicationDbContext>();

            services.AddDbContext<ApplicationDbContext>((serviceProvider, options) =>
            {
                options.UseInMemoryDatabase(_databaseName);
                options.AddInterceptors(
                    serviceProvider.GetRequiredService<SoftDeleteSaveChangesInterceptor>(),
                    serviceProvider.GetRequiredService<AuditableEntitySaveChangesInterceptor>());
            });
        });
    }

    public async Task EnsureInitializedAsync()
    {
        await DatabaseInitializer.InitializeAsync(Services, applyMigrations: false);
    }
}
