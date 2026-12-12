using LHA.Ddd.Application;
using LHA.Shared.Contracts.Identity;
using LHA.Shared.Contracts.Identity.Audit;

namespace LHA.Identity.Application.Contracts;

/// <summary>
/// Application service for security log queries.
/// </summary>
public interface IIdentitySecurityLogAppService : IApplicationService
{
    Task<PagedResultDto<IdentitySecurityLogDto>> GetListAsync(GetSecurityLogsInput input, CancellationToken ct = default);
}
