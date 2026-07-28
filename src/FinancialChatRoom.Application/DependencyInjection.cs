using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace FinancialChatRoom.Application;

/// <summary>Extension methods for registering Application layer services.</summary>
public static class DependencyInjection
{
    /// <summary>Registers MediatR handlers and FluentValidation validators from this assembly.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));

        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        return services;
    }
}
