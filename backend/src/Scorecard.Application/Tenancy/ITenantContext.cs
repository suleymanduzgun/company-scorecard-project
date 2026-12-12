using Scorecard.Domain.Identity;

namespace Scorecard.Application.Tenancy;

public interface ITenantContext
{
    bool IsAuthenticated { get; }
    Guid? OrganizationId { get; }
    Guid? UserId { get; }
    UserRole? Role { get; }
}
