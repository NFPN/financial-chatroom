using FinancialChatRoom.Application;
using FinancialChatRoom.Bot.Stooq;
using FinancialChatRoom.Domain.Entities;
using FinancialChatRoom.Domain.Interfaces;
using FinancialChatRoom.Infrastructure;
using FinancialChatRoom.Infrastructure.Messaging;
using FinancialChatRoom.Infrastructure.Persistence;
using FinancialChatRoom.Web.BackgroundServices;
using FinancialChatRoom.Web.Hubs;
using FinancialChatRoom.Web.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseWindowsService(options => options.ServiceName = "Financial Chat Room Web");

// ── Core layers ───────────────────────────────────────────────────────────────
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHttpContextAccessor();

// ── Blazor Server + Razor Pages ───────────────────────────────────────────────
builder.Services.AddRazorPages();
builder.Services.AddServerSideBlazor();

// ── SignalR hub ───────────────────────────────────────────────────────────────
builder.Services.AddSignalR();

// ── Real-time bridge for Blazor components ────────────────────────────────────
builder.Services.AddSingleton<ChatNotifier>();

// ── Cookie auth ───────────────────────────────────────────────────────────────
// Browser requests (Razor Pages, initial Blazor load) get redirected to /account/login.
// AJAX / JSON API requests get 401/403.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/account/login";
    options.AccessDeniedPath = "/account/login";

    options.Events.OnRedirectToLogin = ctx =>
    {
        if (IsApiRequest(ctx.Request))
        {
            ctx.Response.StatusCode = 401;
            return Task.CompletedTask;
        }
        ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = ctx =>
    {
        if (IsApiRequest(ctx.Request))
        {
            ctx.Response.StatusCode = 403;
            return Task.CompletedTask;
        }
        ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };

    static bool IsApiRequest(HttpRequest req) =>
        req.Headers.Accept.ToString().Contains("application/json") ||
        req.Headers["X-Requested-With"] == "XMLHttpRequest";
});

// ── Background services ───────────────────────────────────────────────────────
var localMode = builder.Configuration.GetValue<bool>("UseLocalMode");

builder.Services.AddHostedService<StockResponseConsumerService>();

if (localMode)
{
    // Embedded bot + Stooq client — no RabbitMQ or separate Bot process required
    builder.Services.AddSingleton<StooqClient>();
    builder.Services.AddHostedService<InMemoryStockBotService>();
}

var app = builder.Build();

// ── DB: apply pending migrations and seed default room ────────────────────────
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.MigrateAsync();

    var rooms = scope.ServiceProvider.GetRequiredService<IChatRoomRepository>();
    if (!(await rooms.GetAllAsync()).Any())
        await rooms.AddAsync(new ChatRoom { Name = "General" });
}

app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

app.MapRazorPages();
app.MapHub<ChatHub>("/chatHub");
app.MapBlazorHub();
app.MapFallbackToPage("/_Host");

app.Run();

