using Scorecard.Application.Tenancy;
using Scorecard.Domain.Common;
using Scorecard.Domain.Customers;
using Scorecard.Domain.Identity;

namespace Scorecard.Application.Customers;

public sealed class ManageCustomersHandler(
    ICustomerRepository repository,
    ITenantContext tenantContext,
    TimeProvider timeProvider)
{
    public async Task<Result<IReadOnlyList<CustomerDto>>> ListAsync(CancellationToken cancellationToken)
    {
        if (!tenantContext.IsAuthenticated || tenantContext.OrganizationId is null)
        {
            return Result<IReadOnlyList<CustomerDto>>.Failure(ErrorCode.Unauthorized, "Oturum gerekli.");
        }

        var customers = await repository.ListAsync(cancellationToken);
        return Result<IReadOnlyList<CustomerDto>>.Success(
            customers.OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase).Select(Map).ToArray());
    }

    public async Task<Result<CustomerDto>> CreateAsync(
        CreateCustomerCommand command,
        CancellationToken cancellationToken)
    {
        var authz = EnsureCanManageSales();
        if (!authz.IsSuccess)
        {
            return Result<CustomerDto>.Failure(authz.Error!.Code, authz.Error.Message);
        }

        var created = Customer.Create(
            tenantContext.OrganizationId!.Value,
            command.Name,
            command.ContactInfo,
            command.Tags,
            timeProvider.GetUtcNow());

        if (!created.IsSuccess)
        {
            return Result<CustomerDto>.Failure(created.Error!.Code, created.Error.Message);
        }

        await repository.AddAsync(created.Value!, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);

        return Result<CustomerDto>.Success(Map(created.Value!));
    }

    public async Task<Result<CustomerDto>> UpdateAsync(
        UpdateCustomerCommand command,
        CancellationToken cancellationToken)
    {
        var authz = EnsureCanManageSales();
        if (!authz.IsSuccess)
        {
            return Result<CustomerDto>.Failure(authz.Error!.Code, authz.Error.Message);
        }

        var existing = await repository.FindByIdAsync(command.Id, cancellationToken);
        if (existing is null)
        {
            return Result<CustomerDto>.Failure(ErrorCode.NotFound, "Müşteri bulunamadı.");
        }

        var updated = existing.Update(command.Name, command.ContactInfo, command.Tags);
        if (!updated.IsSuccess)
        {
            return Result<CustomerDto>.Failure(updated.Error!.Code, updated.Error.Message);
        }

        await repository.SaveChangesAsync(cancellationToken);
        return Result<CustomerDto>.Success(Map(existing));
    }

    private Result EnsureCanManageSales()
    {
        if (!tenantContext.IsAuthenticated || tenantContext.OrganizationId is null || tenantContext.Role is null)
        {
            return Result.Failure(ErrorCode.Unauthorized, "Oturum gerekli.");
        }

        if (tenantContext.Role.Value is not (UserRole.Owner or UserRole.Sales))
        {
            return Result.Failure(
                ErrorCode.Forbidden,
                "Bu işlem yalnızca Sahip veya Satış yetkisine açıktır.");
        }

        return Result.Success();
    }

    private static CustomerDto Map(Customer c) =>
        new(c.Id, c.Name, c.ContactInfo, c.Tags, c.CreatedAtUtc);
}
