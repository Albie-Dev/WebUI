using LHA.Ddd.Domain;

namespace LHA.Notification.Domain.DomainEvents;

public sealed record NotificationExpiredDomainEvent(
    Guid NotificationId,
    Guid? TenantId,
    Guid RecipientId) : IDomainEvent
{
}
