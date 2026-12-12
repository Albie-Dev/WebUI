using LHA.EventBus;

namespace LHA.Identity.Application.Contracts;

/// <summary>Published when login succeeds.</summary>
[EventName("LHA.Identity.Application.Contracts.LoginSucceeded")]
public sealed record LoginSucceededEto(Guid UserId, string UserName)
    : IntegrationEvent
{
    public override string? PartitionKey => "LHA.Identity.Application.Contracts.LoginSucceeded";
}
