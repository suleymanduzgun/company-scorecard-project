namespace Scorecard.Domain.Identity;

public enum UserRole
{
    Owner = 1,
    Sales = 2,
    Finance = 3,
    Viewer = 4
}

public static class UserRoleExtensions
{
    public static bool CanWrite(this UserRole role) => role != UserRole.Viewer;

    public static bool CanManageOrganization(this UserRole role) => role == UserRole.Owner;

    public static string ToDisplayName(this UserRole role) => role switch
    {
        UserRole.Owner => "Sahip",
        UserRole.Sales => "Satış",
        UserRole.Finance => "Finans",
        UserRole.Viewer => "Görüntüleyici",
        _ => role.ToString()
    };

    public static bool TryParseRole(string? value, out UserRole role)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            role = default;
            return false;
        }

        switch (value.Trim().ToLowerInvariant())
        {
            case "owner":
            case "sahip":
                role = UserRole.Owner;
                return true;
            case "sales":
            case "satis":
            case "satış":
                role = UserRole.Sales;
                return true;
            case "finance":
            case "finans":
                role = UserRole.Finance;
                return true;
            case "viewer":
            case "goruntuleyici":
            case "görüntüleyici":
                role = UserRole.Viewer;
                return true;
            default:
                role = default;
                return false;
        }
    }
}
