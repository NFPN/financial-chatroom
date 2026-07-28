using FluentAssertions;
using FinancialChatRoom.Application.Auth.Dtos;
using FinancialChatRoom.Application.Auth.Validators;

namespace FinancialChatRoom.Tests.Auth;

public class LoginValidatorTests
{
    private readonly LoginValidator _validator = new();

    [Fact]
    public async Task ValidCredentials_PassesValidation()
    {
        var result = await _validator.ValidateAsync(new LoginDto("alice", "password123"));
        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("", "password")]
    [InlineData("alice", "")]
    public async Task EmptyFields_FailValidation(string userName, string password)
    {
        var result = await _validator.ValidateAsync(new LoginDto(userName, password));
        result.IsValid.Should().BeFalse();
    }
}
