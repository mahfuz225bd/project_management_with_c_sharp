using ProjectManagement.Domain.ValueObjects;
using ProjectManagement.Infrastructure.Local;
using Microsoft.Data.Sqlite;
using ProjectManagement.Contracts.Projects;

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

    [Fact]
    public async Task OfflineTaskStatusSaveUpdatesCacheAndOutboxInOneLocalTransaction()
    {
        var path = Path.Combine(Path.GetTempPath(), $"project-management-cache-test-{Guid.NewGuid():N}.sqlite");
        try
        {
            var store = new SqliteLocalStore(new SqliteOptions { Path = path });
            await store.InitializeAsync(CancellationToken.None);
            var task = new TaskListItemResponse(7, "Offline task", 2, "Asha Rahman", DateOnly.FromDateTime(DateTime.Today), DateOnly.FromDateTime(DateTime.Today.AddDays(1)), 2m, 100m, "USD", 2, 1, "Not Started", 0m, false, 4);
            await store.CacheTasksAsync(2, 10, [task], CancellationToken.None);
            var inProgress = new ProjectTaskStatusResponse(2, "In Progress", 50m, true);

            await store.QueueTaskStatusAsync(2, task, inProgress, CancellationToken.None);

            var cached = Assert.Single(await store.GetCachedTasksAsync(2, 10, false, CancellationToken.None));
            var pending = Assert.Single(await store.GetPendingTaskStatusAsync(CancellationToken.None));
            Assert.Equal(2, cached.StatusId);
            Assert.Equal(50m, cached.CompletionPercentage);
            Assert.Equal(task.RecordVersion, pending.BaseVersion);
            Assert.Equal(task.TaskId, pending.TaskId);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            foreach (var suffix in new[] { string.Empty, "-wal", "-shm" })
            {
                var target = $"{path}{suffix}";
                if (File.Exists(target))
                    File.Delete(target);
            }
        }
    }

    [Fact]
    public async Task TaskWithLegacyNullCurrencyRemainsReadableInLocalCache()
    {
        var path = Path.Combine(Path.GetTempPath(), $"project-management-null-currency-{Guid.NewGuid():N}.sqlite");
        try
        {
            var store = new SqliteLocalStore(new SqliteOptions { Path = path });
            await store.InitializeAsync(CancellationToken.None);
            var task = new TaskListItemResponse(8, "Legacy task", 2, "Asha Rahman", null, null, null, null, null, 1, 1, "Not Started", 0m, false, 1);

            await store.CacheTasksAsync(2, 10, [task], CancellationToken.None);

            var cached = Assert.Single(await store.GetCachedTasksAsync(2, 10, false, CancellationToken.None));
            Assert.Equal(task.TaskId, cached.TaskId);
            Assert.Equal(string.Empty, cached.CurrencyCode);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            foreach (var suffix in new[] { string.Empty, "-wal", "-shm" })
            {
                var target = $"{path}{suffix}";
                if (File.Exists(target)) File.Delete(target);
            }
        }
    }

    [Fact]
    public async Task ProjectWithLegacyNullCurrencyRemainsReadableInLocalCache()
    {
        var path = Path.Combine(Path.GetTempPath(), $"project-management-null-project-currency-{Guid.NewGuid():N}.sqlite");
        try
        {
            var store = new SqliteLocalStore(new SqliteOptions { Path = path });
            await store.InitializeAsync(CancellationToken.None);
            var project = new ProjectListItemResponse(11, "Legacy project", "Asha Rahman", null, 2, "Medium", 1, "Not Started", 0m, null, false, 1);

            await store.CacheProjectsAsync(2, [project], CancellationToken.None);

            var cached = Assert.Single(await store.GetCachedProjectsAsync(2, false, CancellationToken.None));
            Assert.Equal(project.ProjectId, cached.ProjectId);
            Assert.Equal(string.Empty, cached.CurrencyCode);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            foreach (var suffix in new[] { string.Empty, "-wal", "-shm" })
            {
                var target = $"{path}{suffix}";
                if (File.Exists(target)) File.Delete(target);
            }
        }
    }
}
