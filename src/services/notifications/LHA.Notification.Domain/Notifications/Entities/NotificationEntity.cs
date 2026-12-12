using LHA.Ddd.Domain;
using LHA.MultiTenancy;
using LHA.Notification.Domain.DomainEvents;
using LHA.Notification.Domain.Shared;
using LHA.Notification.Domain.ValueObjects;

namespace LHA.Notification.Domain;

public sealed class NotificationEntity : FullAuditedAggregateRoot<Guid>,
    IMultiTenant
{
    public string CorrelationId { get; private set; } = default!;
    public Guid? BatchId { get; private set; }
    public Guid RecipientId { get; private set; } = default!;
    public CRecipientType RecipientType { get; private set; }
    public CNotificationType Type { get; private set; }
    public CNotificationPriority Priority { get; private set; }
    public CDeliveryStatus Status { get; private set; }
    public string? Subject { get; private set; }
    public string Body { get; private set; } = default!;
    public Dictionary<string, string> Data { get; private set; } = new();
    public string? ImageUrl { get; private set; }
    public string? ActionUrl { get; private set; }
    public Guid? TemplateId { get; private set; }
    public Dictionary<string, object> TemplateVariables { get; private set; } = new();
    public DateTimeOffset? ScheduledTime { get; private set; }
    public DateTimeOffset? ExpirationTime { get; private set; }
    public DateTimeOffset? SentTime { get; private set; }
    public DateTimeOffset? DeliveryTime { get; private set; }
    public DateTimeOffset? ReadTime { get; private set; }
    public DateTimeOffset? FailureTime { get; private set; }
    public int RetryCount { get; private set; }
    public int MaxRetries { get; private set; }
    public List<NotificationChannel> Channels { get; private set; } = new();
    public List<string> Tags { get; private set; } = new();

    public Guid? TenantId { get; private set; }


    private NotificationEntity()
    {
    }

    public NotificationEntity(
        string correlationId,
        Guid recipientId,
        CRecipientType recipientType,
        CNotificationType type,
        CNotificationPriority priority,
        string? subject,
        string body,
        DateTimeOffset occurredAt,
        string? imageUrl = null,
        string? actionUrl = null,
        Guid? templateId = null,
        Dictionary<string, object>? templateVariables = null,
        Dictionary<string, string>? data = null)
    {
        CorrelationId = correlationId;
        RecipientId = recipientId;
        RecipientType = recipientType;
        Type = type;
        Priority = priority;
        Subject = subject;
        Body = body;
        ImageUrl = imageUrl;
        ActionUrl = actionUrl;
        TemplateId = templateId;
        TemplateVariables = templateVariables ?? new();
        Data = data ?? new();
        Status = CDeliveryStatus.Pending;
        MaxRetries = NotificationConstants.MaxRetries;

        AddDomainEvent(new NotificationCreatedDomainEvent(Id, TenantId, RecipientId, Type, Priority, Subject, Body, TemplateId, TemplateVariables, ActionUrl, Data), occurredAt);
    }

    public void AddChannel(NotificationChannel channel)
    {
        if (Channels.All(c => c.Channel != channel.Channel))
        {
            Channels.Add(channel);
        }
    }

    public void MarkAsSent(DateTimeOffset sentAt)
    {
        if (Status != CDeliveryStatus.Sent)
        {
            Status = CDeliveryStatus.Sent;
            SentTime = sentAt;
            AddDomainEvent(new NotificationSentDomainEvent(Id, TenantId, RecipientId), sentAt);
        }
    }

    public void MarkAsDelivered(DateTimeOffset deliveredAt, NotificationChannel channel)
    {
        var channelEntity = Channels.FirstOrDefault(c => c.Channel == channel.Channel);
        if (channelEntity != null)
        {
            channelEntity.MarkAsDelivered(deliveredAt);
            if (!Channels.Any(c => c.Status != CDeliveryStatus.Delivered))
            {
                Status = CDeliveryStatus.Delivered;
                DeliveryTime = deliveredAt;
                AddDomainEvent(new NotificationDeliveredDomainEvent(Id, TenantId, RecipientId), deliveredAt);
            }
        }
    }

    public void MarkAsRead(DateTimeOffset readAt)
    {
        if (Status != CDeliveryStatus.Read)
        {
            Status = CDeliveryStatus.Read;
            ReadTime = readAt;
            AddDomainEvent(new NotificationReadDomainEvent(Id, TenantId, RecipientId), readAt);
        }
    }

    public void MarkAsFailed(DateTimeOffset failedAt, NotificationChannel channel, string reason)
    {
        channel.MarkAsFailed(failedAt, reason);
        RetryCount++;

        if (RetryCount >= MaxRetries)
        {
            Status = CDeliveryStatus.Failed;
            FailureTime = failedAt;
            AddDomainEvent(new NotificationFailedDomainEvent(Id, TenantId, RecipientId, reason), failedAt);
        }
        else
        {
            Status = CDeliveryStatus.Pending;
            AddDomainEvent(new NotificationFailedDomainEvent(Id, TenantId, RecipientId, reason), failedAt);
        }
    }

    public void Cancel()
    {
        if (Status == CDeliveryStatus.Pending)
        {
            Status = CDeliveryStatus.Cancelled;
        }
    }

    public bool IsExpired(DateTimeOffset now)
    {
        return ExpirationTime.HasValue && ExpirationTime.Value < now;
    }

    public void ScheduleFor(DateTimeOffset scheduledAt)
    {
        ScheduledTime = scheduledAt;
        Status = CDeliveryStatus.Queued;
    }

    public void AddTag(string tag)
    {
        if (!Tags.Contains(tag))
        {
            Tags.Add(tag);
        }
    }

    public void SetTemplate(Guid templateId, Dictionary<string, object> variables)
    {
        TemplateId = templateId;
        TemplateVariables = variables;
    }

    public void SetExpirationTime(DateTimeOffset expirationTime)
    {
        ExpirationTime = expirationTime;
    }

    public void UpdateContent(string? subject, string body)
    {
        Subject = subject;
        Body = body;
    }
}
