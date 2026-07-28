namespace FinancialChatRoom.Bot.Services;

/// <summary>RabbitMQ connection settings loaded from configuration.</summary>
public class RabbitMqSettings
{
    public string Host { get; set; } = "localhost";
    public string Username { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public int Port { get; set; } = 5672;
}
