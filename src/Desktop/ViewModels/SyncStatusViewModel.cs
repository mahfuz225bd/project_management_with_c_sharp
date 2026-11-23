using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using ProjectManagement.Infrastructure.Http;
using ProjectManagement.Infrastructure.Local;
using ProjectManagement.Infrastructure.Sync;

namespace Desktop.ViewModels;

/// <summary>Accessible online/offline and local-outbox state with explicit server-confirmation wording.</summary>
public partial class SyncStatusViewModel(ProjectManagementApiClient apiClient, SqliteLocalStore localStore) : ObservableObject
{
    [ObservableProperty] public partial string ConnectionState { get; set; } = "Checking connection";
    [ObservableProperty] public partial string PendingMessage { get; set; } = "No local changes loaded.";
    [ObservableProperty] public partial string DetailMessage { get; set; } = "Saved on this device and synced to the server are different states.";
    [ObservableProperty] public partial bool IsBusy { get; set; }
    public Visibility BusyVisibility => IsBusy ? Visibility.Visible : Visibility.Collapsed;
    partial void OnIsBusyChanged(bool value) => OnPropertyChanged(nameof(BusyVisibility));

    [RelayCommand]
    public async Task RefreshAsync()
    {
        if (IsBusy)
            return;
        IsBusy = true;
        try
        {
            await localStore.InitializeAsync(CancellationToken.None);
            if (await apiClient.IsAvailableAsync(CancellationToken.None))
            {
                ConnectionState = "Online";
                try
                {
                    var result = await new OfflineSyncCoordinator(apiClient, localStore).SynchronizeAsync(CancellationToken.None);
                    DetailMessage = result.Attempted == 0 ? "Synced — there were no pending approved operations." : $"Synced {result.Acknowledged} change(s). {result.Conflicts} need attention; {result.Failed} retry later.";
                }
                catch (ApiException exception)
                {
                    DetailMessage = $"Needs attention — {exception.Message}";
                }
            }
            else
            {
                ConnectionState = "Offline";
                DetailMessage = "Offline — pending changes are retained on this device and will not be reported as synced.";
            }
            var summary = await localStore.GetOutboxSummaryAsync(CancellationToken.None);
            PendingMessage = $"Pending: {summary.Pending}; conflicts: {summary.Conflicts}; failed/retryable: {summary.Failed}.";
        }
        catch (Exception exception)
        {
            Desktop.DesktopDiagnostics.Write(exception, "Synchronization status refresh");
            DetailMessage = "Synchronization status could not be refreshed. Pending local changes were not removed.";
        }
        finally { IsBusy = false; }
    }
}
