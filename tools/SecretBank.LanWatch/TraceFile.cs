using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SecretBank.LanWatch;

internal sealed class TraceFile : IDisposable
{
    private const long MaximumBytes = 50 * 1024 * 1024;
    private static readonly Regex FileName = new(
        @"^secrettrace-(\d{8}T\d{6}Z)-[0-9a-f]{32}\.jsonl$",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
    private readonly FileStream stream;
    public string Path { get; }

    private TraceFile(string path)
    {
        Path = path;
        stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
    }

    public static void Purge(string directory, DateTimeOffset now)
    {
        var root = new DirectoryInfo(directory);
        if (!root.Exists) throw new DirectoryNotFoundException($"Capture directory does not exist: {directory}");
        if ((root.Attributes & FileAttributes.ReparsePoint) != 0)
            throw new IOException("Capture directory must not be a symbolic link or reparse point.");
        var cutoff = now.UtcDateTime.AddDays(-7);
        foreach (var file in root.EnumerateFiles("secrettrace-*.jsonl", SearchOption.TopDirectoryOnly))
        {
            var match = FileName.Match(file.Name);
            if (!match.Success || (file.Attributes & FileAttributes.ReparsePoint) != 0) continue;
            if (!DateTime.TryParseExact(match.Groups[1].Value, "yyyyMMdd'T'HHmmss'Z'",
                    CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var started))
                continue;
            if (started < cutoff && file.LastWriteTimeUtc < cutoff)
            {
                file.Delete();
                Console.WriteLine($"Deleted expired capture: {file.FullName}");
            }
        }
    }

    public static TraceFile Create(string directory, DateTimeOffset now)
    {
        string name = $"secrettrace-{now.UtcDateTime:yyyyMMddTHHmmssZ}-{Guid.NewGuid():N}.jsonl";
        return new TraceFile(System.IO.Path.Combine(directory, name));
    }

    public bool Write(object value, bool reserveEnd = false)
    {
        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(value);
        if (stream.Position + bytes.Length + 1 > MaximumBytes - (reserveEnd ? 4096 : 0)) return false;
        stream.Write(bytes);
        stream.WriteByte((byte)'\n');
        return true;
    }

    public void Flush() => stream.Flush();
    public void Dispose() => stream.Dispose();
}
