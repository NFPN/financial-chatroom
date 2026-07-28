using FinancialChatRoom.Bot.Services;
using FinancialChatRoom.Bot.Stooq;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.Configure<RabbitMqSettings>(builder.Configuration.GetSection("RabbitMQ"));
builder.Services.AddHttpClient<StooqClient>();
builder.Services.AddHostedService<StockBotService>();

var host = builder.Build();
await host.RunAsync();
