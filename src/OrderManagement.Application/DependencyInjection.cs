using Microsoft.Extensions.DependencyInjection;

namespace OrderManagement.Application;

public static class DependencyInjection
{
    /// <summary>Registers every *Handler class in this assembly.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        foreach (var t in typeof(DependencyInjection).Assembly.GetTypes().Where(t => t is { IsClass: true, IsAbstract: false } && t.Name.EndsWith("Handler", StringComparison.Ordinal)))
            services.AddScoped(t);
        services.AddSingleton(TimeProvider.System);
        return services;
    }
}
