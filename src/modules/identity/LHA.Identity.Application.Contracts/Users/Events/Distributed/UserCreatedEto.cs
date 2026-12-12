using LHA.EventBus;

namespace LHA.Identity.Application.Contracts;

/// <summary>Published when a new user is created.</summary>
[EventName("LHA.Identity.Application.Contracts.UserCreated")]
public sealed record UserCreatedEto(Guid UserId, string UserName, string Email, DateTimeOffset CreationTime)
    : IntegrationEvent
{
    public UserCreatedEto() : this(Guid.Empty, string.Empty, string.Empty, default) { }
}
