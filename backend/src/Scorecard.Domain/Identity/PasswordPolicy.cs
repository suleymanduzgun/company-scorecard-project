using Scorecard.Domain.Common;

namespace Scorecard.Domain.Identity;

public static class PasswordPolicy
{
    public const int MinimumLength = 8;

    public static Result Validate(string? password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < MinimumLength)
        {
            return Result.Failure(
                ErrorCode.Validation,
                "Parola en az 8 karakter uzunluğunda olmalıdır.");
        }

        if (!password.Any(char.IsLetter) || !password.Any(char.IsDigit))
        {
            return Result.Failure(
                ErrorCode.Validation,
                "Parola en az bir harf ve bir rakam içermelidir.");
        }

        return Result.Success();
    }
}
