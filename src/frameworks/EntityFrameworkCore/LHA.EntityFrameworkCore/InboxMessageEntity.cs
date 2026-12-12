using LHA.Ddd.Domain;
using LHA.EventBus;
using LHA.MultiTenancy;

namespace LHA.EntityFrameworkCore;

/// <summary>
/// EF Core persistence entity for the idempotent inbox pattern.
/// Inherits full auditing, soft-delete, and tenant ownership from the DDD building blocks.
/// <para>
/// Uses a surrogate <see cref="Entity{TKey}.Id"/> as primary key, with a unique
/// composite index on (<see cref="EventId"/>, <see cref="ConsumerGroup"/>) for deduplication.
/// Maps to/from <see cref="InboxMessageInfo"/> at the persistence boundary.
/// </para>
/// </summary>
public sealed class InboxMessageEntity : FullAuditedEntity<Guid>, IMultiTenant
{
    /// <inheritdoc />
    public Guid? TenantId { get; private set; }

    /// <summary>The event identifier (matches the source event's ID).</summary>
    public required Guid EventId { get; init; }

    /// <summary>Canonical event name.</summary>
    public required string EventName { get; init; }

    /// <summary>Consumer group that processed this event.</summary>
    public required string ConsumerGroup { get; init; }

    /// <summary>UTC time processing completed (<c>null</c> = in-progress or failed).</summary>
    public DateTimeOffset? ProcessedTimeUtc { get; set; }

    /// <summary>
    /// Creates an <see cref="InboxMessageEntity"/> entity from an <see cref="InboxMessageInfo"/> DTO.
    /// </summary>
    public static InboxMessageEntity FromInfo(InboxMessageInfo info)
    {
        ArgumentNullException.ThrowIfNull(info);
        return new InboxMessageEntity
        {
            Id = Guid.CreateVersion7(),
            TenantId = info.TenantId,
            EventId = info.EventId,
            EventName = info.EventName,
            ConsumerGroup = info.ConsumerGroup,
            CreationTime = info.ReceivedTimeUtc,
            ProcessedTimeUtc = info.ProcessedTimeUtc
        };
    }

    /// <summary>
    /// Converts this persistence entity back to a transport-agnostic DTO.
    /// </summary>
    public InboxMessageInfo ToInfo() => new()
    {
        EventId = EventId,
        EventName = EventName,
        ConsumerGroup = ConsumerGroup,
        TenantId = TenantId,
        ReceivedTimeUtc = CreationTime,
        ProcessedTimeUtc = ProcessedTimeUtc
    };
}
