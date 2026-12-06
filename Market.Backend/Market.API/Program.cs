using Market.API;
using Market.API.Middleware;
using Market.Application;
using Market.Infrastructure;
using Serilog;

public partial class Program
{
    private static async Task Main(string[] args)
    {
        //
        // 0) Bootstrap logger (very early, no full config yet)
        //
        Log.Logger = new LoggerConfiguration()
            .WriteTo.Console() // minimal sink so we see startup errors
            .CreateBootstrapLogger();

        try
        {
            Log.Information("Starting Sit&Drive API...");

            //
            // 1) Standard builder (includes appsettings.json, appsettings.{ENV}.json,
            //    environment variables, user-secrets (Dev), and command-line args)
            //
            var builder = WebApplication.CreateBuilder(args);

            // 2) Promote Serilog to full configuration from builder.Configuration
            //    (reads "Serilog" section from appsettings + ENV overrides)
            //
            builder.Host.UseSerilog((ctx, services, cfg) =>
            {
                cfg.ReadFrom.Configuration(ctx.Configuration)   // Serilog section in appsettings
                   .ReadFrom.Services(services)                 // DI enrichers if any
                   .Enrich.FromLogContext()
                   .Enrich.WithThreadId()
                   .Enrich.WithProcessId()
                   .Enrich.WithMachineName();
            });

            // Optional: remove default providers to have only Serilog
            builder.Logging.ClearProviders();

            // ---------------------------------------------------------
            // 3. Layer registrations
            // ---------------------------------------------------------
            builder.Services
                .AddAPI(builder.Configuration, builder.Environment)
                .AddInfrastructure(builder.Configuration, builder.Environment)
                .AddApplication();

            // CORS policy to allow the Angular application, with origins from configuration
            var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

            builder.Services.AddCors(options =>
            {
                options.AddPolicy("AllowAngularDev",
                    policy =>
                    {
                        policy
                            .WithOrigins(allowedOrigins)
                            .AllowAnyHeader()
                            .AllowAnyMethod()
                            .AllowCredentials();
                    });
            });

            var app = builder.Build();

            // ---------------------------------------------------------
            // 4. Middleware pipeline
            // ---------------------------------------------------------
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            // Regional format (numbers, dates) for texts the API builds, e.g. the invoice PDF.
            // useUserOverride: false = the standard culture data (1.234,56), not the server's own Windows settings.
            var culture = new System.Globalization.CultureInfo(
                builder.Configuration["Localization:Culture"] ?? "bs-Latn-BA", useUserOverride: false);
            app.UseRequestLocalization(options =>
            {
                options.DefaultRequestCulture = new Microsoft.AspNetCore.Localization.RequestCulture(culture);
                options.SupportedCultures = [culture];
                options.SupportedUICultures = [culture];
                // One culture for everyone: the browser's Accept-Language does not change it.
                options.RequestCultureProviders.Clear();
            });

            // The request log wraps the exception handler, so it logs the final status code
            // (400, 404, 409, 500) that the handler sets for a rejected request.
            app.UseMiddleware<RequestResponseLoggingMiddleware>();
            app.UseExceptionHandler();

            app.UseHttpsRedirection();
            // CORS must run before authentication and authorization.
            app.UseCors("AllowAngularDev");

            app.UseAuthentication();
            app.UseAuthorization();

            // Counts requests only on endpoints with [EnableRateLimiting] (login, register, email check).
            app.UseRateLimiter();

            app.MapControllers();

            // Database migrations + seeding
            await app.Services.InitializeDatabaseAsync(app.Environment);

            Log.Information("Sit&Drive API started successfully.");
            app.Run();
        }
        catch (HostAbortedException)
        {
            // The EF Core tools stop the host after they get the DbContext; this is not a runtime error.
            Log.Information("Host stopped by the EF Core tools (design time).");
        }
        catch (Exception ex)
        {
            // Any startup failure will be logged here
            Log.Fatal(ex, "Sit&Drive API terminated unexpectedly.");
        }
        finally
        {
            // Ensure all logs are flushed before the app exits
            Log.CloseAndFlush();
        }
    }
}
