using LHA.Ddd.Domain;

namespace LHA.Identity.Domain;

/// <summary>Raised when a new role is created.</summary>
public sealed record RoleCreatedDomainEvent(
    Guid RoleId, string Name, Guid? TenantId) : IDomainEvent;
