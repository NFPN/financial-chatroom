using FluentAssertions;
using FinancialChatRoom.Application.Auth.Dtos;
using FinancialChatRoom.Application.Auth.Validators;

namespace FinancialChatRoom.Tests.Auth;

public class RegisterValidatorTests
{
    private readonly RegisterValidator _validator = new();

    [Theory]
    [InlineData("alice", "alice@example.com", "password123")]
    [InlineData("bob123", "bob@mail.org", "secret")]
    public async Task ValidInput_PassesValidation(string userName, string email, string password)
    {
        var result = await _validator.ValidateAsync(new RegisterDto(userName, email, password));
        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("", "alice@example.com", "password123")]    // empty username
    [InlineData("ab", "alice@example.com", "password123")] // username too short
    [InlineData("alice", "not-an-email", "password123")]    // bad email
    [InlineData("alice", "alice@example.com", "123")]       // password too short
    public async Task InvalidInput_FailsValidation(string userName, string email, string password)
    {
        var result = await _validator.ValidateAsync(new RegisterDto(userName, email, password));
        result.IsValid.Should().BeFalse();
    }
}
