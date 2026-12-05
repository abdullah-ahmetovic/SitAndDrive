using Market.Application.Common.Behaviors;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace Market.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        // MediatR only from the Application layer
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(assembly));

        // FluentValidation from the Application layer
        services.AddValidatorsFromAssembly(assembly);

        // Built-in messages of rules without WithMessage (e.g. GreaterThan) in Bosnian, like the rest of the app.
        ValidatorOptions.Global.LanguageManager.Culture = new System.Globalization.CultureInfo("bs");

        // Pipeline behaviors: every request goes through ValidationBehavior before its handler.
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

        // The clock for validators and handlers ("today", "now"), with the time in BiH as its local time;
        // tests replace it with a fixed time.
        services.AddSingleton<TimeProvider>(new BosniaTimeProvider());

        return services;
    }
}