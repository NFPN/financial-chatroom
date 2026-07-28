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
    /// Registers EF Core, ASP.NET Identity, message bus, and repository implementations.
    /// When <c>UseLocalMode</c> is <c>true</c> in configuration, uses SQLite and an in-memory
    /// channel bus instead of PostgreSQL and RabbitMQ — no external services required.
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var localMode = configuration.GetValue<bool>("UseLocalMode");

        services.AddDbContext<ApplicationDbContext>(options =>
        {
            if (localMode)
                options.UseSqlite(configuration.GetConnectionString("DefaultConnection") ?? "Data Source=chatroom.db");
            else
                options.UseNpgsql(configuration.GetConnectionString("DefaultConnection"));
        });

        services.AddIdentity<ApplicationUser, IdentityRole>(options =>
        {
            options.Password.RequireDigit = false;
            options.Password.RequireUppercase = false;
            options.Password.RequireNonAlphanumeric = false;
            options.Password.RequiredLength = 6;
        })
        .AddEntityFrameworkStores<ApplicationDbContext>()
        .AddDefaultTokenProviders();

        if (localMode)
        {
            services.AddSingleton<InMemoryStockBus>();
            services.AddSingleton<IRabbitMqPublisher, InMemoryRabbitMqPublisher>();
        }
        else
        {
            services.Configure<RabbitMqSettings>(configuration.GetSection("RabbitMQ"));
            services.AddSingleton<IRabbitMqPublisher, RabbitMqPublisher>();
        }

        services.AddScoped<IChatMessageRepository, ChatMessageRepository>();
        services.AddScoped<IChatRoomRepository, ChatRoomRepository>();

        return services;
    }
}
