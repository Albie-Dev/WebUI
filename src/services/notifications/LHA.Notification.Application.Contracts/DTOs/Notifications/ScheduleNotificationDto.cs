using LHA.Notification.Domain.Shared;

namespace LHA.Notification.Application.Contracts;

public record ScheduleNotificationDto(
    Guid RecipientId,
    CRecipientType RecipientType,
    CNotificationType Type,
    CNotificationPriority Priority,
    string? Subject,
    string Body,
    Dictionary<string, string>? Data,
    string? ImageUrl,
    string? ActionUrl,
    Guid? TemplateId,
    Dictionary<string, object>? TemplateVariables,
    List<string>? Tags,
    DateTimeOffset ScheduledTime,
    DateTimeOffset? ExpirationTime,
    List<CNotificationChannel>? Channels,
    bool SkipRateLimit);
