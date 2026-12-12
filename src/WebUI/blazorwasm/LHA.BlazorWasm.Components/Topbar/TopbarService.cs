using LHA.BlazorWasm.Components.Breadcrumb;
using LHA.BlazorWasm.HttpApi.Client.Clients;
using LHA.BlazorWasm.HttpApi.Client.Core;
using LHA.BlazorWasm.Services.Auth;
using LHA.BlazorWasm.Services.Toast;
using Microsoft.AspNetCore.Components.Authorization;
using System.Net;

namespace LHA.BlazorWasm.Components.Topbar;

public class TopbarService : ITopbarService
{
    private readonly IToastService _toastService;
    private readonly AuthApiClient _authApiClient;
    private readonly ApiAuthenticationStateProvider _authStateProvider;
    private readonly IPermissionService _permissionService;
    private readonly TimeProvider _timeProvider;

    public TopbarState State { get; } = new();

    public TopbarService(
        IToastService toastService,
        AuthApiClient authApiClient,
        AuthenticationStateProvider authStateProvider,
        IPermissionService permissionService,
        TimeProvider timeProvider)
    {
        _toastService = toastService;
        _authApiClient = authApiClient;
        _authStateProvider = (ApiAuthenticationStateProvider)authStateProvider;
        _permissionService = permissionService;
        _timeProvider = timeProvider;
    }

    public void ToggleSidebar()
    {
        State.SetSidebarState(!State.IsSidebarCollapsed);
    }

    public void SetSidebarCollapsed(bool collapsed)
    {
        State.SetSidebarState(collapsed);
    }
    public void SetLoading(bool isLoading)
    {
        State.IsLoading = isLoading;
        State.NotifyStateChanged();
    }

    public void AddNotification(NotificationModel notification)
    {
        if (notification.CreationTime == default)
            notification.CreationTime = _timeProvider.GetLocalNow().DateTime;
        State.AddNotification(notification);

        // Integrate with Toast system
        _toastService.Show(notification.Message, MapSeverity(notification.Severity), notification.Title);
    }

    public void SetNotifications(IEnumerable<NotificationModel> notifications)
    {
        var items = notifications.ToList();
        foreach (var notification in items)
        {
            if (notification.CreationTime == default)
                notification.CreationTime = _timeProvider.GetLocalNow().DateTime;
        }

        State.UpdateNotifications(items);
    }

    public void MarkAsRead(string notificationId)
    {
        var notification = State.Notifications.FirstOrDefault(n => n.Id == notificationId);
        if (notification != null)
        {
            notification.IsRead = true;
            State.NotifyStateChanged();
        }
    }

    public void MarkAllAsRead()
    {
        foreach (var notification in State.Notifications)
        {
            notification.IsRead = true;
        }
        State.NotifyStateChanged();
    }

    public void SetUser(UserInfoModel user)
    {
        State.SetUser(user);
    }

    public void SetBreadcrumbs(IEnumerable<BreadcrumbItemModel> items)
    {
        State.SetBreadcrumbs(items.ToList());
    }

    public void RegisterDynamicItem(TopbarItemModel item)
    {
        State.DynamicItems.Add(item);
        State.DynamicItems = State.DynamicItems.OrderBy(i => i.Order).ToList();
        State.NotifyStateChanged();
    }

    public void UnregisterDynamicItem(string itemId)
    {
        State.DynamicItems.RemoveAll(i => i.Id == itemId);
        State.NotifyStateChanged();
    }

    public async Task LoadUserProfileAsync(bool forceRefresh = false)
    {
        // Don't refresh if user is already loaded unless explicitly requested
        if (!forceRefresh && State.User != null) return;


        try
        {
            SetLoading(true);
            var currentUser = await _authApiClient.GetCurrentUserAsync();
            if (currentUser != null)
            {
                SetUser(new UserInfoModel
                {
                    DisplayName = currentUser.Name ?? currentUser.UserName,
                    Email = currentUser.Email,
                    Role = currentUser.Roles.FirstOrDefault() // Just take the first one for now
                });

                _permissionService.SetPermissions(currentUser.Permissions);
            }
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            // If the user entity is not found (e.g. database was dropped but token still exists),
            // log out the user so they can log back in with a fresh identity.
            await LogoutAsync();
            // Do NOT re-throw here. By not throwing, we allow the component to finish 
            // initialization in a "Logged Out" state, which is handled gracefully by UI.
        }
        finally
        {
            SetLoading(false);
        }
    }

    public async Task LogoutAsync()
    {
        await _authStateProvider.MarkUserAsLoggedOutAsync();
        SetUser(null!); // Clear user state in Topbar
        _toastService.Show("Logged out successfully", CToastLevel.Info);
    }


    private CToastLevel MapSeverity(NotificationSeverity severity) => severity switch
    {
        NotificationSeverity.Success => CToastLevel.Success,
        NotificationSeverity.Warning => CToastLevel.Warning,
        NotificationSeverity.Error => CToastLevel.Error,
        _ => CToastLevel.Info
    };
}
