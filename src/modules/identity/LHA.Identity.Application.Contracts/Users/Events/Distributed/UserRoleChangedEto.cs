using LHA.EventBus;

namespace LHA.Identity.Application.Contracts;

/// <summary>Published when a user's role membership changes.</summary>
[EventName("LHA.Identity.Application.Contracts.UserRoleChanged")]
public sealed record UserRoleChangedEto(Guid UserId, Guid RoleId, bool IsAdded)
    : IntegrationEvent;
