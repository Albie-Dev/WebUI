using LHA.Ddd.Domain;
using LHA.MultiTenancy;
using LHA.Notification.Domain.Shared;

namespace LHA.Notification.Domain;

public sealed class NotificationBatchEntity : FullAuditedEntity<Guid>,
    IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public string Name { get; private set; } = default!;
    public CBatchStatus Status { get; private set; }
    public long TotalCount { get; private set; }
    public long SentCount { get; private set; }
    public long DeliveredCount { get; private set; }
    public long FailedCount { get; private set; }
    public long PendingCount { get; private set; }
    public string? TemplateId { get; private set; }
    public DateTimeOffset? ScheduledTime { get; private set; }
    public DateTimeOffset? StartTime { get; private set; }
    public DateTimeOffset? CompletionTime { get; private set; }

    public NotificationBatchEntity()
    {
    }

    public NotificationBatchEntity(
        string name,
        string? templateId = null)
    {
        Name = name;
        TemplateId = templateId;
        Status = CBatchStatus.Draft;
        TotalCount = 0;
        SentCount = 0;
        DeliveredCount = 0;
        FailedCount = 0;
        PendingCount = 0;
    }

    public void SetRecipients(long totalCount, DateTimeOffset scheduledAt)
    {
        TotalCount = totalCount;
        PendingCount = totalCount;
        Status = CBatchStatus.Scheduled;
        ScheduledTime = scheduledAt;
    }

    public void StartProcessing(DateTimeOffset startedAt)
    {
        if (Status == CBatchStatus.Scheduled)
        {
            Status = CBatchStatus.Processing;
            StartTime = startedAt;
        }
    }

    public void MarkAsSent(int count)
    {
        SentCount += count;
        PendingCount -= count;
    }

    public void MarkAsDelivered(int count)
    {
        DeliveredCount += count;
    }

    public void MarkAsFailed(int count)
    {
        FailedCount += count;
        PendingCount -= count;
    }

    public void Complete(DateTimeOffset completedAt)
    {
        Status = CBatchStatus.Completed;
        CompletionTime = completedAt;
    }

    public void Fail(string reason, DateTimeOffset completedAt)
    {
        Status = CBatchStatus.Failed;
        CompletionTime = completedAt;
    }
}
