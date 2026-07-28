using FluentValidation;
using FinancialChatRoom.Application.Auth.Dtos;

namespace FinancialChatRoom.Application.Auth.Validators;

/// <summary>Validates registration input before creating a new user account.</summary>
public class RegisterValidator : AbstractValidator<RegisterDto>
{
    public RegisterValidator()
    {
        RuleFor(x => x.UserName)
            .NotEmpty()
            .MinimumLength(3)
            .MaximumLength(50);

        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress();

        RuleFor(x => x.Password)
            .NotEmpty()
            .MinimumLength(6);
    }
}
