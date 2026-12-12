using LHA.Shared.Contracts.AuditLog;
using LHA.Ddd.Application;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Mvc;
using LHA.Account.Application.Contracts.Permissions;
using LHA.Auditing;
using LHA.AuditLog.Application.Contracts;
using LHA.Shared.Domain.AuditLogs;
using LHA.Shared.Domain.AuditLogActions;
using LHA.Shared.Domain.EntityChanges;
using LHA.Shared.Domain.EntityPropertyChanges;
using LHA.Shared.Contracts.BackgroundJobs;
using Hangfire;

namespace LHA.Account.HttpApi;

/// <summary>
/// Audit log endpoints scoped to the Account service, providing cross-tenant visibility for host admins.
/// </summary>
public static class AccountAuditLogEndpoints
{
    /// <summary>
    /// Maps all account-level audit log endpoints.
    /// </summary>
    public static IEndpointRouteBuilder MapAccountAuditLogEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapVersionedGroup("Account", "/api/v{version:apiVersion}/account/audit-logs")
            .WithTags("AccountAuditLogs")
            .RequireAuthorization()
            .WithMetadata(new DisableAuditingAttribute());

        // CHỈ CẦN 1 ENDPOINT DUY NHẤT:
        // Hệ thống tự động nhận diện Host Admin tại DbContext level để ngắt tenant filter.
        group.MapGet("/", async (
            [AsParameters] AuditLogPagedQuery input,
            [FromServices] IAuditLogAppService service) =>
        {
            var result = await service.GetAuditLogWithPaginationAsync(input.ToRequest());
            return Results.Ok(ApiResponse<PagedResultDto<AuditLogDto>>.Ok(result));
        })
        .RequireAuthorization(AccountPermissions.AuditLogManagement.Read)
        .WithName("GetAccountAuditLogs")
        .WithSummary("Returns paged audit logs. Automatically handles cross-tenant view for Host Admins via DbContext.")
        .Produces<ApiResponse<PagedResultDto<AuditLogDto>>>();

        group.MapGet("/deletion-dashboard", async (
            [FromServices] IAuditLogAppService service,
            [FromServices] JobStorage jobStorage,
            CancellationToken cancellationToken) =>
        {
            var monitoringApi = jobStorage.GetMonitoringApi();
            var stats = monitoringApi.GetStatistics();
            var auditRecordCount = await service.GetAuditLogCountAsync(
                new AuditLogPagedRequest { DisableTenantFilter = true },
                cancellationToken);

            var result = new AuditDeletionDashboardDto
            {
                AuditRecordCount = auditRecordCount,
                BackgroundJobStatistics = new StatisticsDto
                {
                    Servers = stats.Servers,
                    Recurring = stats.Recurring,
                    Enqueued = stats.Enqueued,
                    Queues = stats.Queues,
                    Scheduled = stats.Scheduled,
                    Processing = stats.Processing,
                    Succeeded = stats.Succeeded,
                    Failed = stats.Failed,
                    Deleted = stats.Deleted,
                    Retries = stats.Retries,
                    Awaiting = stats.Awaiting
                },
                Servers = monitoringApi.Servers().Select(server => new ServerDto
                {
                    Name = server.Name,
                    WorkersCount = server.WorkersCount,
                    StartTime = server.StartedAt,
                    Queues = server.Queues?.ToList() ?? [],
                    Heartbeat = server.Heartbeat
                }).ToList(),
                Queues = monitoringApi.Queues().Select(queue => new QueueWithTopEnqueuedJobsDto
                {
                    Name = queue.Name,
                    Length = queue.Length,
                    Fetched = queue.Fetched,
                    FirstJobs = queue.FirstJobs.Select(job => new EnqueuedJobDto
                    {
                        JobId = job.Key,
                        Method = job.Value.Job?.Method.Name,
                        State = job.Value.State
                    }).ToList()
                }).ToList(),
                ProcessingJobs = monitoringApi.ProcessingJobs(0, 50).Select(job => new ProcessingJobDto
                {
                    JobId = job.Key,
                    JobMethod = job.Value.Job?.Method.Name,
                    LoadExceptionMessage = job.Value.LoadException?.Message,
                    InProcessingState = job.Value.InProcessingState,
                    ServerId = job.Value.ServerId,
                    StartTime = job.Value.StartedAt
                }).ToList(),
                FailedJobs = monitoringApi.FailedJobs(0, 50).Select(job => new FailedJobDto
                {
                    JobId = job.Key,
                    Method = job.Value.Job?.Method.Name,
                    ExceptionDetails = job.Value.ExceptionDetails,
                    FailureTime = job.Value.FailedAt
                }).ToList(),
                SucceededJobs = monitoringApi.SucceededJobs(0, 50).Select(job => new SucceededJobDto
                {
                    JobId = job.Key,
                    JobMethod = job.Value.Job?.Method.Name,
                    LoadExceptionMessage = job.Value.LoadException?.Message,
                    Result = job.Value.Result?.ToString(),
                    TotalDuration = job.Value.TotalDuration,
                    SuccessTime = job.Value.SucceededAt,
                    InSucceededState = job.Value.InSucceededState
                }).ToList(),
                DeletedJobs = monitoringApi.DeletedJobs(0, 50).Select(job => new DeletedJobDto
                {
                    JobId = job.Key,
                    JobMethod = job.Value.Job?.Method.Name,
                    LoadExceptionMessage = job.Value.LoadException?.Message,
                    DeletionTime = job.Value.DeletedAt,
                    InDeletedState = job.Value.InDeletedState
                }).ToList(),
                SucceededJobsByDate = new Dictionary<DateTime, long>(monitoringApi.SucceededByDatesCount()),
                FailedJobsByDate = new Dictionary<DateTime, long>(monitoringApi.FailedByDatesCount()),
                SucceededJobsByHour = new Dictionary<DateTime, long>(monitoringApi.HourlySucceededJobs()),
                FailedJobsByHour = new Dictionary<DateTime, long>(monitoringApi.HourlyFailedJobs())
            };

            return Results.Ok(ApiResponse<AuditDeletionDashboardDto>.Ok(result));
        })
        .RequireAuthorization(AccountPermissions.AuditLogManagement.Read)
        .WithName("GetAccountAuditDeletionDashboard")
        .WithSummary("Returns Account audit-log totals and live Hangfire operational metrics for the deletion dashboard.")
        .Produces<ApiResponse<AuditDeletionDashboardDto>>();

        group.MapGet("/{id:guid}", async (
            Guid id,
            [FromServices] IAuditLogAppService service) =>
        {
            var result = await service.GetAuditLogDetailAsync(id);
            return Results.Ok(ApiResponse<AuditLogDto>.Ok(result));
        })
        .RequireAuthorization(AccountPermissions.AuditLogManagement.Read)
        .WithName("GetAccountAuditLog")
        .WithSummary("Gets a specific audit log by ID.")
        .Produces<ApiResponse<AuditLogDto>>();

        group.MapGet("/actions", async (
            [AsParameters] AuditLogActionPagedQuery input,
            [FromServices] IAuditLogAppService service) =>
        {
            var result = await service.GetAuditLogActionsWithPaginationAsync(input.ToRequest());
            return Results.Ok(ApiResponse<PagedResultDto<AuditLogActionDto>>.Ok(result));
        })
        .RequireAuthorization(AccountPermissions.AuditLogManagement.Read)
        .WithName("GetAccountAuditLogActions")
        .WithSummary("Returns paged audit log actions.")
        .Produces<ApiResponse<PagedResultDto<AuditLogActionDto>>>();

        group.MapGet("/entity-changes", async (
            [AsParameters] EntityChangePagedQuery input,
            [FromServices] IAuditLogAppService service) =>
        {
            var result = await service.GetEntityChangesWithPaginationAsync(input.ToRequest());
            return Results.Ok(ApiResponse<PagedResultDto<EntityChangeDto>>.Ok(result));
        })
        .RequireAuthorization(AccountPermissions.AuditLogManagement.Read)
        .WithName("GetAccountEntityChanges")
        .WithSummary("Returns paged entity changes.")
        .Produces<ApiResponse<PagedResultDto<EntityChangeDto>>>();

        group.MapGet("/entity-property-changes", async (
            [AsParameters] EntityPropertyChangePagedQuery input,
            [FromServices] IAuditLogAppService service) =>
        {
            var result = await service.GetEntityPropertyChangesWithPaginationAsync(input.ToRequest());
            return Results.Ok(ApiResponse<PagedResultDto<EntityPropertyChangeDto>>.Ok(result));
        })
        .RequireAuthorization(AccountPermissions.AuditLogManagement.Read)
        .WithName("GetAccountEntityPropertyChanges")
        .WithSummary("Returns paged entity property changes.")
        .Produces<ApiResponse<PagedResultDto<EntityPropertyChangeDto>>>();

        group.MapDelete("/{id:guid}", async (
            Guid id,
            [FromServices] IAuditLogAppService service) =>
        {
            await service.DeleteAuditLogAsync(id);
            return Results.NoContent();
        })
        .RequireAuthorization(AccountPermissions.AuditLogManagement.Delete)
        .WithName("DeleteAccountAuditLog")
        .WithSummary("Deletes a specific audit log.")
        .Produces(204);

        group.MapDelete("/older-than", async (
            DateTimeOffset cutoffTime,
            [FromServices] IAuditLogAppService service) =>
        {
            var count = await service.DeleteAuditLogOlderThanAsync(cutoffTime);
            return Results.Ok(ApiResponse<int>.Ok(count));
        })
        .RequireAuthorization(AccountPermissions.AuditLogManagement.Delete)
        .WithName("DeleteOlderAccountAuditLogs")
        .WithSummary("Deletes audit logs older than the specified date.")
        .Produces<ApiResponse<int>>();

        return endpoints;
    }
}
