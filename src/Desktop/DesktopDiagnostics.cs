using System.Text.RegularExpressions;

namespace Desktop;

/// <summary>Writes crash diagnostics locally without recording request payloads or credentials.</summary>
internal static partial class DesktopDiagnostics
{
    private static readonly object FileLock = new();
    private static readonly string LogPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ProjectManagement", "logs", "desktop-errors.log");

    public static void WriteInformation(string source, string message)
    {
        try
        {
            lock (FileLock)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
                File.AppendAllText(LogPath, $"[{DateTimeOffset.UtcNow:O}] {source}: {Redact(message)}{Environment.NewLine}");
            }
        }
        catch
        {
            // Diagnostics must never cause or worsen an application shutdown.
        }
    }

    public static void Write(Exception exception, string source)
    {
        try
        {
            var entry = new System.Text.StringBuilder()
                .AppendLine(System.Globalization.CultureInfo.InvariantCulture, $"[{DateTimeOffset.UtcNow:O}] {source}");
            for (Exception? current = exception; current is not null; current = current.InnerException)
            {
                entry.AppendLine(current.GetType().FullName);
                entry.AppendLine(Redact(current.Message));
                if (!string.IsNullOrWhiteSpace(current.StackTrace))
                    entry.AppendLine(Redact(current.StackTrace));
            }

            lock (FileLock)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
                File.AppendAllText(LogPath, entry.AppendLine().ToString());
            }
        }
        catch
        {
            // Diagnostics must never cause or worsen an application shutdown.
        }
    }

    private static string Redact(string value) => SecretAssignmentRegex().Replace(value, "$1=[REDACTED]");

    [GeneratedRegex("(?i)(password|passwd|pwd|token|authorization|secret|hash|recovery.?code)(?:[\\\"']?\\s*[:=]\\s*[\\\"']?)(?:Bearer\\s+)?[^\\s,;\\\"'}]+")]
    private static partial Regex SecretAssignmentRegex();
}
