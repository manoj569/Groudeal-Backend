using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace GroupBuy.IntegrationTests;

// Opt-in, value-free lifecycle/resource evidence. Never changes GC, deadlines or host policy.
internal static class TestHostDiagnostics
{
    private static readonly object Gate = new();
    private static long nextId, started, stopped;

    internal static void Observe(IHost host)
    {
        var configured = Environment.GetEnvironmentVariable("GROUPBUY_TEST_LIFECYCLE_LOG");
        if (string.IsNullOrEmpty(configured)) return;
        var path = Path.GetFullPath(configured);
        var allowed = Path.GetFullPath(Path.Combine(DatabaseFixture.FindRepositoryRoot(), ".local")) + Path.DirectorySeparatorChar;
        if (!path.StartsWith(allowed, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Test lifecycle evidence must remain repository-local.");
        var id = Interlocked.Increment(ref nextId);
        Interlocked.Increment(ref started);
        Write(path, id, "started");
        host.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopped.Register(() =>
        {
            Interlocked.Increment(ref stopped);
            Write(path, id, "stopped");
        });
    }

    internal static async Task<T> Registration<T>(string label, Func<Task<T>> action)
    {
        var configured = Environment.GetEnvironmentVariable("GROUPBUY_TEST_LIFECYCLE_LOG");
        if (string.IsNullOrEmpty(configured)) return await action();
        var parent = Path.GetDirectoryName(Path.GetFullPath(configured))!;
        var allowed = Path.GetFullPath(Path.Combine(DatabaseFixture.FindRepositoryRoot(), ".local")) + Path.DirectorySeparatorChar;
        if (!(parent + Path.DirectorySeparatorChar).StartsWith(allowed, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Registration evidence must remain repository-local.");
        var path = Path.Combine(parent, "registration-lifecycle.jsonl");
        var id = Guid.NewGuid();
        var safeLabel = new string(label.Where(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_').Take(48).ToArray());
        var elapsed = Stopwatch.StartNew();
        var outcome = "running";
        void Record(string kind)
        {
            var record = new { atUtc = DateTimeOffset.UtcNow, id, kind, label = safeLabel,
                elapsedMs = elapsed.ElapsedMilliseconds, outcome, pendingWorkItems = ThreadPool.PendingWorkItemCount,
                memoryLoadBytes = GC.GetGCMemoryInfo().MemoryLoadBytes };
            try { lock (Gate) { Directory.CreateDirectory(parent); File.AppendAllText(path, JsonSerializer.Serialize(record) + Environment.NewLine); } }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                // Diagnostics must never replace an original registration failure.
                Debug.WriteLine("Registration diagnostics unavailable.");
            }
        }
        Record("started");
        try { var result = await action(); outcome = "completed"; return result; }
        catch (Exception error) { outcome = error.GetType().Name; throw; }
        finally { Record("finished"); }
    }

    private static void Write(string path, long id, string kind)
    {
        var info = GC.GetGCMemoryInfo();
        using var process = Process.GetCurrentProcess();
        var record = new
        {
            atUtc = DateTimeOffset.UtcNow, id, kind,
            started = Interlocked.Read(ref started), stopped = Interlocked.Read(ref stopped),
            privateBytes = process.PrivateMemorySize64, residentBytes = process.WorkingSet64,
            managedHeapBytes = info.HeapSizeBytes, managedCommittedBytes = info.TotalCommittedBytes,
            memoryLoadBytes = info.MemoryLoadBytes, totalAvailableBytes = info.TotalAvailableMemoryBytes,
            gen2Collections = GC.CollectionCount(2), pendingWorkItems = ThreadPool.PendingWorkItemCount
        };
        lock (Gate)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.AppendAllText(path, JsonSerializer.Serialize(record) + Environment.NewLine);
        }
    }
}
