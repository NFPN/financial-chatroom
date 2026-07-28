namespace FinancialChatRoom.Application.Auth.Dtos;

/// <summary>Data required to register a new user account.</summary>
public record RegisterDto(string UserName, string Email, string Password);
