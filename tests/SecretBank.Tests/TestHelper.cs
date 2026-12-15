// ============================================================================
// Copyright (c) 2026 Edwin West. Licensed under the MIT License (see LICENSE).
// AI-GENERATED CODE: This file was written by Claude (Anthropic), following
// TestHelper in edwest19/SecretLead.
// SecretBank is a project built with AI-generated code; see README.md.
// ============================================================================
using System.Text.Json;

[assembly: Parallelize(Scope = ExecutionScope.MethodLevel)]

namespace SecretBank.Tests;

/// <summary>Shared test helpers.</summary>
internal static class TestHelper
{
    /// <summary>Finds the repository root (the folder containing SecretBank.slnx) from the test's output folder.</summary>
    public static string RepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "SecretBank.slnx")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException("Could not find SecretBank.slnx above " + AppContext.BaseDirectory);
    }

    /// <summary>Reads a file in the repository, given its path parts from the root.</summary>
    public static string ReadRepoFile(params string[] path) =>
        File.ReadAllText(Path.Combine([RepoRoot(), .. path]));

    /// <summary>True for files under build output or git folders.</summary>
    public static bool IsBuildOutput(string root, string file)
    {
        var parts = Path.GetRelativePath(root, file).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return parts.Any(p => p is "bin" or "obj" or ".git" or ".vs" or "TestResults");
    }

    /// <summary>
    /// Parses a PowerShell file with Windows PowerShell 5.1 and returns its parse errors ("" when none),
    /// or null when Windows PowerShell is not available (not Windows).
    /// </summary>
    public static string? WindowsPowerShellParseErrors(string script)
    {
        var powershell = Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe");
        if (!OperatingSystem.IsWindows() || !File.Exists(powershell))
        {
            return null;
        }

        // -Command appends extra arguments to the command text, so the path goes inside it, quoted.
        var quoted = "'" + script.Replace("'", "''") + "'";
        var command = "$e = $null; $t = $null; [void][System.Management.Automation.Language.Parser]::ParseFile(" + quoted + ", [ref]$t, [ref]$e); " +
                      "$e | ForEach-Object { $_.Extent.StartLineNumber.ToString() + ': ' + $_.Message }; exit @($e).Count";
        var start = new System.Diagnostics.ProcessStartInfo(powershell) { RedirectStandardOutput = true, UseShellExecute = false };
        foreach (var argument in new[] { "-NoProfile", "-NonInteractive", "-Command", command })
        {
            start.ArgumentList.Add(argument);
        }

        using var process = System.Diagnostics.Process.Start(start)!;
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return process.ExitCode == 0 ? "" : $"exit {process.ExitCode}: {output}";
    }

    /// <summary>
    /// Runs a script file in Windows PowerShell 5.1 under the computer's own execution policy, and returns
    /// its exit code and combined output, or null when Windows PowerShell is not available.
    /// </summary>
    public static (int ExitCode, string Output)? RunWindowsPowerShellFile(string script, params string[] arguments)
    {
        var powershell = Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe");
        if (!OperatingSystem.IsWindows() || !File.Exists(powershell))
        {
            return null;
        }

        var start = new System.Diagnostics.ProcessStartInfo(powershell)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (var argument in new[] { "-NoProfile", "-NonInteractive", "-File", script }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        using var process = System.Diagnostics.Process.Start(start)!;
        var stderr = process.StandardError.ReadToEndAsync();
        var stdout = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, stdout + stderr.Result);
    }

    /// <summary>The contents of every ```powershell fenced block in a Markdown text, with the line it starts on.</summary>
    public static List<(int Line, string[] Lines)> PowerShellBlocks(string markdown) => FencedBlocks(markdown, "powershell");

    /// <summary>The contents of every fenced block in the given language, with the line it starts on.</summary>
    public static List<(int Line, string[] Lines)> FencedBlocks(string markdown, string language)
    {
        var blocks = new List<(int, string[])>();
        var lines = markdown.Replace("\r\n", "\n").Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            if (lines[i].Trim() == "```" + language)
            {
                var body = new List<string>();
                var j = i + 1;
                for (; j < lines.Length && lines[j].Trim() != "```"; j++)
                {
                    body.Add(lines[j].Trim());
                }

                blocks.Add((i + 1, body.ToArray()));
                i = j;
            }
        }

        return blocks;
    }

    /// <summary>Converts spaced hex such as "00 11 22" to bytes.</summary>
    public static byte[] Hex(string value) => Convert.FromHexString(value.Replace(" ", ""));

    /// <summary>
    /// Writes a synthetic LanWatch capture file: one SYN every two minutes (five per minute when
    /// <paramref name="burst"/>), then an end record. Moved unchanged from the old console tests.
    /// </summary>
    public static void CreateStudyTrace(string path, DateTimeOffset start, int minutes, uint dropped, bool burst = false)
    {
        using var writer = new StreamWriter(path);
        void Write(object value) => writer.WriteLine(JsonSerializer.Serialize(value));
        Write(new { type = "session", version = 1, startedUtc = start, device = "test", seconds = minutes * 60 });
        int count = 0;
        for (int i = 0; i < minutes; i += 2)
        {
            for (int j = 0; j < (burst ? 5 : 1); j++)
            {
                Write(new
                {
                    type = "packet",
                    observedUtc = start.AddMinutes(i).AddSeconds(j + 1),
                    packet = new { Protocol = "TCP", TcpFlags = 2, DestinationPort = 443 + j },
                });
                count++;
            }
        }

        Write(new
        {
            type = "end",
            endedUtc = start.AddMinutes(minutes),
            packetsSaved = count,
            packetsObserved = count,
            reason = "timeout",
            stats = new { Received = count, Dropped = dropped, InterfaceDropped = 0 },
        });
    }
}

/// <summary>A private temporary folder for one test, deleted afterwards.</summary>
internal sealed class TempFolder : IDisposable
{
    public TempFolder()
    {
        FullPath = Path.Combine(Path.GetTempPath(), "secretbank-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(FullPath);
    }

    public string FullPath { get; }

    public string PathOf(string name) => Path.Combine(FullPath, name);

    public void Dispose()
    {
        try
        {
            Directory.Delete(FullPath, recursive: true);
        }
        catch (IOException)
        {
            // A leftover temp folder is harmless.
        }
    }
}
