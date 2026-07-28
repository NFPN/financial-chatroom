using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using FinancialChatRoom.Domain.Interfaces;
using FinancialChatRoom.Infrastructure.Entities;
using FinancialChatRoom.Infrastructure.Messaging;
using FinancialChatRoom.Infrastructure.Persistence;
using FinancialChatRoom.Infrastructure.Persistence.Repositories;

namespace FinancialChatRoom.Infrastructure;

/// <summary>Extension methods for registering Infrastructure layer services.</summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers EF Core (PostgreSQL), ASP.NET Identity, RabbitMQ publisher, and repository implementations.
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

        services.AddIdentity<ApplicationUser, IdentityRole>(options =>
        {
            options.Password.RequireDigit = false;
            options.Password.RequireUppercase = false;
            options.Password.RequireNonAlphanumeric = false;
            options.Password.RequiredLength = 6;
        })
        .AddEntityFrameworkStores<ApplicationDbContext>()
        .AddDefaultTokenProviders();

        services.Configure<RabbitMqSettings>(configuration.GetSection("RabbitMQ"));
        services.AddSingleton<IRabbitMqPublisher, RabbitMqPublisher>();

        services.AddScoped<IChatMessageRepository, ChatMessageRepository>();
        services.AddScoped<IChatRoomRepository, ChatRoomRepository>();

        return services;
    }
}
