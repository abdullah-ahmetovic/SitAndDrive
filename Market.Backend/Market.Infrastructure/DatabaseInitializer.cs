using Market.Domain.SitDrive.Entities;
using Market.Infrastructure.Database;
using Market.Infrastructure.Database.Seeders;
using Market.Shared.Constants;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Market.Infrastructure;

public static class DatabaseInitializer
{
    /// <summary>
    /// Centralized migration and seeding.
    /// </summary>
    public static async Task InitializeDatabaseAsync(this IServiceProvider services, IHostEnvironment env)
    {
        await using var scope = services.CreateAsyncScope();
        var ctx = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<Person>>();

        if (env.IsTest())
        {
            await ctx.Database.EnsureCreatedAsync();
            await DynamicDataSeeder.SeedAsync(ctx, hasher);
            return;
        }

        // SQL Server or similar
        await ctx.Database.MigrateAsync();//update-database

        if (env.IsDevelopment())
        {
            await DynamicDataSeeder.SeedAsync(ctx, hasher);
            // Demo rentals, so closing a rental, payments, refunds and the dashboard can be tried on the first start.
            await DemoDataSeeder.SeedAsync(ctx, scope.ServiceProvider.GetRequiredService<TimeProvider>());
        }
    }
}