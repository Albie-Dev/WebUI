using LHA.Ddd.Domain;

namespace LHA.Notification.Domain.DomainEvents;

public sealed record TemplateCreatedDomainEvent(
    Guid TemplateId,
    Guid? TenantId,
    string Code) : IDomainEvent
{
}
