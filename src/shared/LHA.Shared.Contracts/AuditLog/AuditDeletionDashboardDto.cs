using LHA.Shared.Contracts.BackgroundJobs;

namespace LHA.Shared.Contracts.AuditLog;

/// <summary>
/// Aggregated live data for the audit deletion operations dashboard.
/// </summary>
public sealed class AuditDeletionDashboardDto
{
    /// <summary>
    /// Current number of Account-service audit records visible to the host administrator.
    /// </summary>
    public long AuditRecordCount { get; set; }

    /// <summary>
    /// Current aggregate Hangfire job statistics for the Account service.
    /// </summary>
    public StatisticsDto BackgroundJobStatistics { get; set; } = new();

    /// <summary>
    /// Active Hangfire processing servers and their worker capacity.
    /// </summary>
    public List<ServerDto> Servers { get; set; } = [];

    /// <summary>
    /// Current Hangfire queues and queue depth.
    /// </summary>
    public List<QueueWithTopEnqueuedJobsDto> Queues { get; set; } = [];

    /// <summary>
    /// Jobs currently running on Account-service Hangfire workers.
    /// </summary>
    public List<ProcessingJobDto> ProcessingJobs { get; set; } = [];

    /// <summary>
    /// Recent failed Hangfire jobs.
    /// </summary>
    public List<FailedJobDto> FailedJobs { get; set; } = [];

    /// <summary>
    /// Recent successful Hangfire jobs.
    /// </summary>
    public List<SucceededJobDto> SucceededJobs { get; set; } = [];

    /// <summary>
    /// Recent deleted Hangfire jobs.
    /// </summary>
    public List<DeletedJobDto> DeletedJobs { get; set; } = [];

    /// <summary>
    /// Successful Hangfire job counts grouped by date.
    /// </summary>
    public Dictionary<DateTime, long> SucceededJobsByDate { get; set; } = [];

    /// <summary>
    /// Failed Hangfire job counts grouped by date.
    /// </summary>
    public Dictionary<DateTime, long> FailedJobsByDate { get; set; } = [];

    /// <summary>
    /// Successful Hangfire job counts grouped by hour.
    /// </summary>
    public Dictionary<DateTime, long> SucceededJobsByHour { get; set; } = [];

    /// <summary>
    /// Failed Hangfire job counts grouped by hour.
    /// </summary>
    public Dictionary<DateTime, long> FailedJobsByHour { get; set; } = [];
}
