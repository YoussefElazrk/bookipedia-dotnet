using Bookipedia.Domain;
using Bookipedia.Domain.Carting;
using Bookipedia.Domain.Catalog;
using Bookipedia.Domain.Ordering;
using Bookipedia.Infrastructure.Data;
using Bookipedia.Infrastructure.Identity;
using Bookipedia.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Bookipedia.Infrastructure;

/// <summary>
/// One entry point that wires the database, Identity and the services into the container.
/// Program.cs stays a table of contents instead of a 200-line setup script.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");

        services.AddDbContext<BookipediaDbContext>(options => options.UseSqlite(connectionString));

        services
            .AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                options.SignIn.RequireConfirmedAccount = false;
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireNonAlphanumeric = false;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
            })
            .AddEntityFrameworkStores<BookipediaDbContext>()
            .AddDefaultTokenProviders();

        services.AddSingleton(configuration.GetSection("Store").Get<StoreSettings>() ?? new StoreSettings());

        services.AddScoped<ICartService, CartService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<ICatalogService, CatalogService>();
        services.AddScoped<IAdminCatalogService, AdminCatalogService>();

        return services;
    }
}
