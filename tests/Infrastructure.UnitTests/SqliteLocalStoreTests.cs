using ProjectManagement.Domain.ValueObjects;
using ProjectManagement.Infrastructure.Local;
using Microsoft.Data.Sqlite;

namespace Infrastructure.UnitTests;

public sealed class SqliteLocalStoreTests
{
    [Fact]
    public async Task OutboxSurvivesFailureAndPreservesTheOperation()
    {
        var path = Path.Combine(Path.GetTempPath(), $"project-management-test-{Guid.NewGuid():N}.sqlite");
        try
        {
            var store = new SqliteLocalStore(new SqliteOptions { Path = path });
            await store.InitializeAsync(CancellationToken.None);
            var operation = new SyncOperation(Guid.NewGuid(), "profile.update", "{\"firstName\":\"Asha\"}", DateTimeOffset.UtcNow);

            await store.EnqueueAsync(operation, CancellationToken.None);
            await store.MarkFailedAsync(operation.OperationId, "temporary network interruption", CancellationToken.None);
            var pending = await store.GetPendingAsync(10, CancellationToken.None);

            var saved = Assert.Single(pending);
            Assert.Equal(operation.OperationId, saved.OperationId);
            Assert.Equal(SyncOperationStatus.Failed, saved.Status);
            Assert.Equal(1, saved.AttemptCount);
            Assert.Contains("network", saved.LastError, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (File.Exists(path))
                File.Delete(path);
            if (File.Exists($"{path}-wal"))
                File.Delete($"{path}-wal");
            if (File.Exists($"{path}-shm"))
                File.Delete($"{path}-shm");
        }
    }
}
