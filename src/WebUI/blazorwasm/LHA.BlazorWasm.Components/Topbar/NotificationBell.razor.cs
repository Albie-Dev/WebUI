using Microsoft.AspNetCore.Components;

namespace LHA.BlazorWasm.Components.Topbar;

public partial class NotificationBell : LHAComponentBase
{
    [Inject] public ITopbarService TopbarService { get; set; } = default!;
    [Inject] public TimeProvider TimeProvider { get; set; } = default!;

    [Parameter] public int Count { get; set; }

    private bool _isOpen;

    private void ToggleDropdown()
    {
        _isOpen = !_isOpen;
    }

    private void MarkAllAsRead()
    {
        TopbarService.MarkAllAsRead();
    }

    private void HandleClick(NotificationModel notification)
    {
        TopbarService.MarkAsRead(notification.Id);
        if (!string.IsNullOrEmpty(notification.Link))
        {
            Navigation.NavigateTo(notification.Link);
        }
        _isOpen = false;
    }

    private string DefaultIcon(NotificationSeverity severity) => severity switch
    {
        NotificationSeverity.Success => """<i class="bi bi-check-circle"></i>""",
        NotificationSeverity.Warning => """<i class="bi bi-exclamation-triangle"></i>""",
        NotificationSeverity.Error => """<i class="bi bi-x-circle"></i>""",
        _ => """<i class="bi bi-info-circle"></i>"""
    };

    private string GetTimeAgo(DateTime dateTime)
    {
        var span = TimeProvider.GetLocalNow().DateTime - dateTime;
        if (span.TotalDays > 365) return L("Notifications.YearsAgo", (int)(span.TotalDays / 365));
        if (span.TotalDays > 30) return L("Notifications.MonthsAgo", (int)(span.TotalDays / 30));
        if (span.TotalDays > 7) return L("Notifications.WeeksAgo", (int)(span.TotalDays / 7));
        if (span.TotalDays > 1) return L("Notifications.DaysAgo", (int)span.TotalDays);
        if (span.TotalHours > 1) return L("Notifications.HoursAgo", (int)span.TotalHours);
        if (span.TotalMinutes > 1) return L("Notifications.MinutesAgo", (int)span.TotalMinutes);
        return L("Notifications.JustNow");
    }
}
