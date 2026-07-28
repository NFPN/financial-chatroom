using Microsoft.EntityFrameworkCore;
using FinancialChatRoom.Application;
using FinancialChatRoom.Domain.Entities;
using FinancialChatRoom.Domain.Interfaces;
using FinancialChatRoom.Infrastructure;
using FinancialChatRoom.Infrastructure.Persistence;
using FinancialChatRoom.Api.Hubs;
using FinancialChatRoom.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.ConfigureApplicationCookie(options =>
{
    // Return HTTP 401/403 instead of redirect for API clients
    options.Events.OnRedirectToLogin = ctx =>
    {
        ctx.Response.StatusCode = 401;
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = ctx =>
    {
        ctx.Response.StatusCode = 403;
        return Task.CompletedTask;
    };
});

builder.Services.AddSignalR();
builder.Services.AddControllers();
builder.Services.AddHostedService<StockResponseConsumerService>();
builder.Services.AddOpenApi();

var app = builder.Build();

// Apply schema and seed default room
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.EnsureCreatedAsync();

    var rooms = scope.ServiceProvider.GetRequiredService<IChatRoomRepository>();
    if (!(await rooms.GetAllAsync()).Any())
        await rooms.AddAsync(new ChatRoom { Name = "General" });
}

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<ChatHub>("/chatHub");

app.Run();

// Exposes Program to WebApplicationFactory in integration tests
public partial class Program { };

