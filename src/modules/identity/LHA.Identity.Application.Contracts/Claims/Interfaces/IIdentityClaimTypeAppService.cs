using LHA.Ddd.Application;
using LHA.Shared.Contracts.Identity;
using LHA.Shared.Contracts.Identity.Claims;

namespace LHA.Identity.Application.Contracts;

/// <summary>
/// Application service for claim type management.
/// </summary>
public interface IIdentityClaimTypeAppService : IApplicationService
{
    Task<IdentityClaimTypeDto> GetAsync(Guid id, CancellationToken ct = default);
    Task<PagedResultDto<IdentityClaimTypeDto>> GetListAsync(GetClaimTypesInput input, CancellationToken ct = default);
    Task<IdentityClaimTypeDto> CreateAsync(CreateOrUpdateClaimTypeInput input, CancellationToken ct = default);
    Task<IdentityClaimTypeDto> UpdateAsync(Guid id, CreateOrUpdateClaimTypeInput input, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
