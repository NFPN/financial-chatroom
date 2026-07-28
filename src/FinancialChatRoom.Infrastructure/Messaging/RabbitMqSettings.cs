namespace FinancialChatRoom.Infrastructure.Messaging;

/// <summary>Configuration options for the RabbitMQ connection.</summary>
public class RabbitMqSettings
{
    public string Host { get; set; } = "localhost";
    public string Username { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public int Port { get; set; } = 5672;
}
