namespace FinancialChatRoom.Application.Auth.Dtos;

/// <summary>Credentials used to authenticate an existing user.</summary>
public record LoginDto(string UserName, string Password);
