using LHA.Notification.Domain.Shared;

namespace LHA.Notification.Application.Contracts;

public record BatchDetailDto(
    Guid Id,
    Guid TenantId,
    string Name,
    CBatchStatus Status,
    long TotalCount,
    long SentCount,
    long DeliveredCount,
    long FailedCount,
    long PendingCount,
    Guid? TemplateId,
    DateTimeOffset? ScheduledTime,
    DateTimeOffset? StartTime,
    DateTimeOffset? CompletionTime,
    DateTimeOffset CreationTime,
    DateTimeOffset LastModificationTime,
    List<BatchRecipientDto> Recipients);
