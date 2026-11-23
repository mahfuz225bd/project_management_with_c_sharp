using ProjectManagement.Infrastructure.Http;
using ProjectManagement.Infrastructure.Local;

namespace ProjectManagement.Infrastructure.Sync;

/// <summary>Uploads approved queued operations once the API connection is restored.</summary>
public sealed class OfflineSyncCoordinator(ProjectManagementApiClient apiClient, SqliteLocalStore localStore)
{
    public async Task<SyncRunResult> SynchronizeAsync(CancellationToken cancellationToken)
    {
        var operations = await localStore.GetPendingTaskStatusAsync(cancellationToken);
        var acknowledged = 0;
        var conflicts = 0;
        var failed = 0;
        foreach (var operation in operations)
        {
            try
            {
                await localStore.MarkProcessingAsync(operation.OperationId, cancellationToken);
                var response = await apiClient.SynchronizeTaskStatusAsync(operation, cancellationToken);
                await localStore.MarkTaskStatusSynchronizedAsync(response, cancellationToken);
                acknowledged++;
            }
            catch (ApiException exception) when (exception.StatusCode is 409 or 403 or 400)
            {
                await localStore.MarkConflictAsync(operation.OperationId, exception.Message, cancellationToken);
                conflicts++;
            }
            catch (HttpRequestException exception)
            {
                await localStore.MarkFailedAsync(operation.OperationId, exception.Message, cancellationToken);
                failed++;
                break;
            }
            catch (ApiException exception)
            {
                await localStore.MarkFailedAsync(operation.OperationId, exception.Message, cancellationToken);
                failed++;
            }
        }
        return new SyncRunResult(acknowledged, conflicts, failed, operations.Count);
    }
}

/// <summary>Outcome displayed without claiming unsuccessful changes were synchronized.</summary>
public sealed record SyncRunResult(int Acknowledged, int Conflicts, int Failed, int Attempted);
