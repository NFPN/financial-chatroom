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

var builder = WebApplication.CreateBuilder(args);

// ── Core layers ───────────────────────────────────────────────────────────────
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// ── Blazor Server ─────────────────────────────────────────────────────────────
builder.Services.AddRazorPages();
builder.Services.AddServerSideBlazor();

// ── SignalR hub + controllers (for external / API-test clients) ───────────────
builder.Services.AddSignalR();
builder.Services.AddControllers();

// ── Real-time bridge for Blazor components ────────────────────────────────────
builder.Services.AddSingleton<ChatNotifier>();

// ── Cookie auth: return 401/403 instead of redirects for API clients ──────────
builder.Services.ConfigureApplicationCookie(options =>
{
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

// ── Background services ───────────────────────────────────────────────────────
var localMode = builder.Configuration.GetValue<bool>("UseLocalMode");

builder.Services.AddHostedService<StockResponseConsumerService>();

if (localMode)
{
    // Embedded bot + Stooq client — no RabbitMQ or separate Bot process required
    builder.Services.AddHttpClient<StooqClient>();
    builder.Services.AddHostedService<InMemoryStockBotService>();
}

var app = builder.Build();

// ── DB: create schema and seed default room ───────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.EnsureCreatedAsync();

    var rooms = scope.ServiceProvider.GetRequiredService<IChatRoomRepository>();
    if (!(await rooms.GetAllAsync()).Any())
        await rooms.AddAsync(new ChatRoom { Name = "General" });
}

if (app.Environment.IsDevelopment())
{
    // development-only tools can be added here
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<ChatHub>("/chatHub");
app.MapBlazorHub();
app.MapFallbackToPage("/_Host");

app.Run();

