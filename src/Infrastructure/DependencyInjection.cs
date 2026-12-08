using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SportHub.Application.Common.Interfaces;
using SportHub.Infrastructure.Email;
using SportHub.Infrastructure.Identity;
using SportHub.Infrastructure.Payments;
using SportHub.Infrastructure.Persistence;
using SportHub.Infrastructure.Persistence.Interceptors;
using SportHub.Infrastructure.Persistence.Queries;
using SportHub.Infrastructure.Persistence.Repositories;

namespace SportHub.Infrastructure;

/// <summary>
/// Registers EF Core, PostgreSQL, ASP.NET Core Identity, and infrastructure adapters.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        bool allowInMemoryDatabase = false)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddDistributedMemoryCache();

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.SecretKey) && options.SecretKey.Length >= 32,
                "Jwt:SecretKey must be configured with at least 32 characters.")
            .ValidateOnStart();

        services.Configure<EmailOptions>(configuration.GetSection(EmailOptions.SectionName));

        services.AddScoped<SoftDeleteSaveChangesInterceptor>();
        services.AddScoped<AuditableEntitySaveChangesInterceptor>();

        bool useInMemory = configuration.GetValue<bool>("Database:UseInMemory");
        if (useInMemory)
        {
            if (!allowInMemoryDatabase)
            {
                throw new InvalidOperationException(
                    "Database:UseInMemory can only be enabled in Development or Testing environments.");
            }

            string databaseName = configuration["Database:InMemoryName"] ?? "SportHub_Dev";
            services.AddDbContext<ApplicationDbContext>((serviceProvider, options) =>
            {
                options.UseInMemoryDatabase(databaseName);
                options.AddInterceptors(
                    serviceProvider.GetRequiredService<SoftDeleteSaveChangesInterceptor>(),
                    serviceProvider.GetRequiredService<AuditableEntitySaveChangesInterceptor>());
            });
        }
        else
        {
            string connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");

            services.AddDbContext<ApplicationDbContext>((serviceProvider, options) =>
            {
                options.UseNpgsql(connectionString, npgsql =>
                {
                    npgsql.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName);
                });
                options.AddInterceptors(
                    serviceProvider.GetRequiredService<SoftDeleteSaveChangesInterceptor>(),
                    serviceProvider.GetRequiredService<AuditableEntitySaveChangesInterceptor>());
            });
        }

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());

        services
            .AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireDigit = true;
                options.Password.RequireNonAlphanumeric = false;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
            })
            .AddRoles<ApplicationRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>();

        services.AddScoped<IIdentityService, IdentityService>();
        services.AddScoped<IEmailSender, DevEmailSender>();
        services.AddScoped<ICourtCatalogQueries, CourtCatalogQueries>();
        services.AddScoped<ICourtSlotOccupancyReader, BookingSlotOccupancyReader>();
        services.AddScoped<IBookingRepository, BookingRepository>();
        services.AddScoped<IBookingQueries, BookingQueries>();
        services.AddScoped<IAdminCatalogRepository, AdminCatalogRepository>();
        services.AddSingleton<IPaymentGateway, MockPaymentGateway>();
        services.AddSingleton<ExpiredBookingCleanupService>();
        services.AddHostedService(sp => sp.GetRequiredService<ExpiredBookingCleanupService>());

        return services;
    }
}
