using LHA.EventBus;

namespace LHA.Identity.Application.Contracts;

/// <summary>Published when login fails.</summary>
[EventName("LHA.Identity.Application.Contracts.LoginFailed")]
public sealed record LoginFailedEto(string UserNameOrEmail, string Reason)
    : IntegrationEvent;
