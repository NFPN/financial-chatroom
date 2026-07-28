using FluentValidation;
using FinancialChatRoom.Application.Auth.Dtos;

namespace FinancialChatRoom.Application.Auth.Validators;

/// <summary>Validates login credentials before attempting sign-in.</summary>
public class LoginValidator : AbstractValidator<LoginDto>
{
    public LoginValidator()
    {
        RuleFor(x => x.UserName).NotEmpty();
        RuleFor(x => x.Password).NotEmpty();
    }
}
