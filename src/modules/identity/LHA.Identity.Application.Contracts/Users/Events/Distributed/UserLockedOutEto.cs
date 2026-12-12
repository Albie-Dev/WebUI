using LHA.EventBus;

namespace LHA.Identity.Application.Contracts;

/// <summary>Published when a user is locked out.</summary>
[EventName("LHA.Identity.Application.Contracts.UserLockedOut")]
public sealed record UserLockedOutEto(Guid UserId, DateTimeOffset LockoutEnd)
    : IntegrationEvent;
