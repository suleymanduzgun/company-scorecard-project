using Scorecard.Domain.Common;

namespace Scorecard.Domain.Identity;

public sealed class User
{
    public const int MaxFailedLoginAttempts = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; }
    public string FullName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string NormalizedEmail { get; private set; } = string.Empty;
    public string? PasswordHash { get; private set; }
    public AuthProvider AuthProvider { get; private set; }
    public string? ExternalProviderSubject { get; private set; }
    public UserRole Role { get; private set; }
    public int FailedLoginAttempts { get; private set; }
    public DateTimeOffset? LockedUntilUtc { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private User()
    {
    }

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    public static Result<User> CreateLocal(
        Guid organizationId,
        string fullName,
        string email,
        string passwordHash,
        UserRole role,
        DateTimeOffset createdAtUtc)
    {
        var baseValidation = ValidateBasicFields(organizationId, fullName, email);
        if (!baseValidation.IsSuccess)
        {
            return Result<User>.Failure(baseValidation.Error!.Code, baseValidation.Error.Message);
        }

        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            return Result<User>.Failure(ErrorCode.Validation, "Parola özeti boş olamaz.");
        }

        var normalized = NormalizeEmail(email);
        return Result<User>.Success(new User
        {
            Id = Guid.CreateVersion7(),
            OrganizationId = organizationId,
            FullName = fullName.Trim(),
            Email = normalized,
            NormalizedEmail = normalized,
            PasswordHash = passwordHash,
            AuthProvider = AuthProvider.Local,
            Role = role,
            FailedLoginAttempts = 0,
            CreatedAtUtc = createdAtUtc
        });
    }

    public static Result<User> CreateExternal(
        Guid organizationId,
        string fullName,
        string email,
        AuthProvider provider,
        string externalSubject,
        UserRole role,
        DateTimeOffset createdAtUtc)
    {
        var baseValidation = ValidateBasicFields(organizationId, fullName, email);
        if (!baseValidation.IsSuccess)
        {
            return Result<User>.Failure(baseValidation.Error!.Code, baseValidation.Error.Message);
        }

        if (provider == AuthProvider.Local || string.IsNullOrWhiteSpace(externalSubject))
        {
            return Result<User>.Failure(ErrorCode.Validation, "Geçersiz dış kimlik sağlayıcı bilgisi.");
        }

        var normalized = NormalizeEmail(email);
        return Result<User>.Success(new User
        {
            Id = Guid.CreateVersion7(),
            OrganizationId = organizationId,
            FullName = fullName.Trim(),
            Email = normalized,
            NormalizedEmail = normalized,
            AuthProvider = provider,
            ExternalProviderSubject = externalSubject.Trim(),
            Role = role,
            FailedLoginAttempts = 0,
            CreatedAtUtc = createdAtUtc
        });
    }

    public bool IsLockedOut(DateTimeOffset utcNow) =>
        LockedUntilUtc.HasValue && LockedUntilUtc.Value > utcNow;

    public void RecordFailedLogin(DateTimeOffset utcNow)
    {
        if (LockedUntilUtc.HasValue && LockedUntilUtc.Value <= utcNow)
        {
            FailedLoginAttempts = 0;
            LockedUntilUtc = null;
        }

        FailedLoginAttempts++;
        if (FailedLoginAttempts >= MaxFailedLoginAttempts)
        {
            LockedUntilUtc = utcNow.Add(LockoutDuration);
        }
    }

    public void RecordSuccessfulLogin()
    {
        FailedLoginAttempts = 0;
        LockedUntilUtc = null;
    }

    public void LinkExternalProvider(AuthProvider provider, string externalSubject)
    {
        if (provider != AuthProvider.Local && !string.IsNullOrWhiteSpace(externalSubject))
        {
            AuthProvider = provider;
            ExternalProviderSubject = externalSubject.Trim();
        }
    }

    public Result ChangeRole(UserRole newRole, int activeOwnerCount)
    {
        if (Role == UserRole.Owner && newRole != UserRole.Owner && activeOwnerCount <= 1)
        {
            return Result.Failure(
                ErrorCode.Conflict,
                "Kurumda en az bir Sahip kalmalıdır; son Sahip kullanıcısının rolü düşürülemez.");
        }

        Role = newRole;
        return Result.Success();
    }

    private static Result ValidateBasicFields(Guid organizationId, string fullName, string email)
    {
        if (organizationId == Guid.Empty)
        {
            return Result.Failure(ErrorCode.Validation, "Kurum kimliği zorunludur.");
        }

        var trimmedName = fullName?.Trim() ?? string.Empty;
        if (trimmedName.Length < 2 || trimmedName.Length > 120)
        {
            return Result.Failure(ErrorCode.Validation, "Ad Soyad 2 ile 120 karakter arasında olmalıdır.");
        }

        var trimmedEmail = email?.Trim() ?? string.Empty;
        var atIndex = trimmedEmail.IndexOf('@');
        if (trimmedEmail.Length < 5 || trimmedEmail.Length > 254 || atIndex <= 0 || atIndex == trimmedEmail.Length - 1 || trimmedEmail.Contains(' '))
        {
            return Result.Failure(ErrorCode.Validation, "Geçerli bir e-posta adresi giriniz.");
        }

        return Result.Success();
    }
}
