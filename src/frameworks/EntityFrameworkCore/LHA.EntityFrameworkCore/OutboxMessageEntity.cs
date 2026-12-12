using System.Text.Json;
using LHA.Ddd.Domain;
using LHA.EventBus;
using LHA.MultiTenancy;

namespace LHA.EntityFrameworkCore;

/// <summary>
/// EF Core persistence entity for the transactional outbox pattern.
/// Inherits full auditing, soft-delete, and tenant ownership from the DDD building blocks.
/// <para>
/// Maps to/from <see cref="OutboxMessageInfo"/> at the persistence boundary
/// via <see cref="FromInfo"/> and <see cref="ToInfo"/>.
/// </para>
/// </summary>
public sealed class OutboxMessageEntity : FullAuditedEntity<Guid>, IMultiTenant
{
    /// <inheritdoc />
    public Guid? TenantId { get; private set; }

    /// <summary>Canonical event name for deserialization routing.</summary>
    public required string EventName { get; init; }

    /// <summary>Schema version of the event.</summary>
    public int EventVersion { get; init; } = 1;

    /// <summary>Serialized event payload (JSON/binary).</summary>
    public required byte[] Payload { get; init; }

    /// <summary>JSON-serialized <see cref="EventMetadata"/> for transport headers.</summary>
    public string? MetadataJson { get; init; }

    /// <summary>UTC time the message was forwarded to the transport (<c>null</c> = pending).</summary>
    public DateTimeOffset? ProcessedTimeUtc { get; set; }

    /// <summary>Number of failed delivery attempts.</summary>
    public int RetryCount { get; set; }

    /// <summary>Partition key for ordered delivery.</summary>
    public string? PartitionKey { get; init; }

    /// <summary>
    /// Creates an <see cref="OutboxMessageEntity"/> entity from an <see cref="OutboxMessageInfo"/> DTO.
    /// </summary>
    public static OutboxMessageEntity FromInfo(OutboxMessageInfo info)
    {
        ArgumentNullException.ThrowIfNull(info);
        return new OutboxMessageEntity
        {
            Id = info.Id,
            TenantId = info.TenantId ?? info.Metadata?.TenantId,
            EventName = info.EventName,
            EventVersion = info.EventVersion,
            Payload = info.Payload,
            MetadataJson = info.Metadata is not null
                ? JsonSerializer.Serialize(info.Metadata)
                : null,
            CreationTime = info.CreationTimeUtc,
            ProcessedTimeUtc = info.ProcessedTimeUtc,
            RetryCount = info.RetryCount,
            PartitionKey = info.PartitionKey
        };
    }

    /// <summary>
    /// Converts this persistence entity back to a transport-agnostic DTO.
    /// </summary>
    public OutboxMessageInfo ToInfo()
    {
        var metadata = MetadataJson is not null
            ? JsonSerializer.Deserialize<EventMetadata>(MetadataJson)
            : null;

        if (metadata is not null && metadata.TenantId != TenantId)
            metadata = metadata with { TenantId = TenantId };

        return new OutboxMessageInfo
        {
            Id = Id,
            EventName = EventName,
            EventVersion = EventVersion,
            Payload = Payload,
            Metadata = metadata,
            TenantId = TenantId,
            CreationTimeUtc = CreationTime,
            ProcessedTimeUtc = ProcessedTimeUtc,
            RetryCount = RetryCount,
            PartitionKey = PartitionKey
        };
    }
}
