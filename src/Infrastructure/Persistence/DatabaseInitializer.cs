using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SportHub.Domain.Enums;
using SportHub.Infrastructure.Identity;

namespace SportHub.Infrastructure.Persistence;

/// <summary>
/// Ensures required identity roles exist and optionally seeds development accounts.
/// </summary>
public static class DatabaseInitializer
{
    public static async Task InitializeAsync(
        IServiceProvider serviceProvider,
        bool applyMigrations,
        CancellationToken cancellationToken = default)
    {
        using IServiceScope scope = serviceProvider.CreateScope();
        ApplicationDbContext dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        RoleManager<ApplicationRole> roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
        UserManager<ApplicationUser> userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        IConfiguration configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        ILoggerFactory loggerFactory = scope.ServiceProvider.GetRequiredService<ILoggerFactory>();
        ILogger logger = loggerFactory.CreateLogger("DatabaseInitializer");

        if (applyMigrations && dbContext.Database.IsRelational())
        {
            await dbContext.Database.MigrateAsync(cancellationToken);
        }

        foreach (string roleName in Enum.GetNames<UserRole>())
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new ApplicationRole(roleName));
            }
        }

        bool seedEnabled = configuration.GetValue<bool>("SeedDevData:Enabled");
        if (!seedEnabled)
        {
            return;
        }

        await SeedAccountAsync(
            userManager,
            configuration["SeedDevData:AdminEmail"],
            configuration["SeedDevData:AdminPassword"],
            "Quản trị viên SportHub",
            "0901000001",
            nameof(UserRole.Admin),
            logger);

        await SeedAccountAsync(
            userManager,
            configuration["SeedDevData:StaffEmail"],
            configuration["SeedDevData:StaffPassword"],
            "Nhân viên SportHub",
            "0901000002",
            nameof(UserRole.Staff),
            logger);

        await CatalogSeeder.SeedSampleCatalogAsync(dbContext, cancellationToken);
    }

    private static async Task SeedAccountAsync(
        UserManager<ApplicationUser> userManager,
        string? email,
        string? password,
        string fullName,
        string phoneNumber,
        string roleName,
        ILogger logger)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        ApplicationUser? existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            return;
        }

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            FullName = fullName,
            PhoneNumber = phoneNumber,
            EmailConfirmed = true,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };

        IdentityResult createResult = await userManager.CreateAsync(user, password);
        if (createResult.Succeeded)
        {
            await userManager.AddToRoleAsync(user, roleName);
            logger.LogInformation("Seeded development account for role {RoleName}", roleName);
        }
    }
}
