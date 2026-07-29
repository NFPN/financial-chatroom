using FinancialChatRoom.Bot.Services;
using FinancialChatRoom.Bot.Stooq;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddWindowsService(options => options.ServiceName = "Financial Chat Room Bot");

builder.Services.Configure<RabbitMqSettings>(builder.Configuration.GetSection("RabbitMQ"));
builder.Services.AddSingleton<StooqClient>();
builder.Services.AddHostedService<StockBotService>();

var host = builder.Build();
await host.RunAsync();
