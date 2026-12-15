// ============================================================================
// Copyright (c) 2026 Edwin West. Licensed under the MIT License (see LICENSE).
// AI-GENERATED CODE: This file was written by Claude (Anthropic), following
// RepositoryRulesTests in edwest19/SecretLead.
// SecretBank is a project built with AI-generated code; see README.md.
// ============================================================================
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using static SecretBank.Tests.TestHelper;

namespace SecretBank.Tests;

/// <summary>
/// Enforces the repository's rules (CLAUDE.md "Ground rules"): Microsoft packages only, no network
/// API in the tools, PowerShell scripts that download or run nothing from the internet, scripts that
/// change the computer support -WhatIf, and the README's AI-reader note. If one of these fails, a
/// change broke a rule; fix the change, don't loosen the test without the owner's approval.
/// </summary>
[TestClass]
public sealed class RepositoryRulesTests
{
    // Every NuGet package the repo may use. All are published by Microsoft.
    private static readonly string[] AllowedPackages =
    [
        "MSTest", // Microsoft's test framework (tests only)
    ];

    // Tool code. Tests are left out because they name these APIs themselves.
    private static readonly string[] ToolFolders = ["tools"];

    [TestMethod]
    public void OnlyAllowedMicrosoftPackagesAreReferenced()
    {
        var root = RepoRoot();
        var used = new List<string>();

        foreach (var file in Directory.EnumerateFiles(root, "*.*", SearchOption.AllDirectories)
                     .Where(f => f.EndsWith(".csproj", StringComparison.Ordinal) || f.EndsWith(".props", StringComparison.Ordinal) || f.EndsWith(".targets", StringComparison.Ordinal))
                     .Where(f => !IsBuildOutput(root, f)))
        {
            foreach (var reference in XDocument.Load(file).Descendants().Where(e => e.Name.LocalName == "PackageReference"))
            {
                var id = (string?)reference.Attribute("Include") ?? (string?)reference.Attribute("Update") ?? "";
                used.Add(id);
                Assert.Contains(id, AllowedPackages, $"Package '{id}' in {Path.GetRelativePath(root, file)} is not on the allowed list.");
            }
        }

        Assert.IsNotEmpty(used, "Expected to find the test project's package reference.");
    }

    [TestMethod]
    public void ToolsHaveNoNetworkAccess()
    {
        // LanWatch reads packets through the locally installed Npcap driver; it opens no connection.
        var network = new Regex(
            @"\bSystem\.Net\.(Http|Sockets|WebSockets|NetworkInformation|Mail|Quic|Security)\b" +
            @"|\bHttpClient\b|\bWebClient\b|\bWebRequest\b|\bTcpClient\b|\bUdpClient\b|\bTcpListener\b|\bWebSocket\b" +
            @"|\bpcap_sendpacket\b|\bpcap_inject\b");
        var root = RepoRoot();
        var filesChecked = 0;

        foreach (var folder in ToolFolders)
        {
            foreach (var file in Directory.EnumerateFiles(Path.Combine(root, folder), "*.cs", SearchOption.AllDirectories)
                         .Where(f => !IsBuildOutput(root, f)))
            {
                filesChecked++;
                var lines = File.ReadAllLines(file);
                for (var i = 0; i < lines.Length; i++)
                {
                    Assert.IsFalse(network.IsMatch(lines[i]),
                        $"Network API found in {Path.GetRelativePath(root, file)} line {i + 1}: {lines[i].Trim()}");
                }
            }
        }

        Assert.IsGreaterThan(0, filesChecked, "Expected to scan the tools' source files.");
    }

    [TestMethod]
    public void LanWatch_OpensTheAdapterWithoutPromiscuousMode()
    {
        // README ("Computer names and LAN monitoring") and tools/SecretBank.LanWatch/README.md say the
        // adapter is opened without promiscuous mode and captures at most 96 bytes per frame.
        var code = ReadRepoFile("tools", "SecretBank.LanWatch", "Npcap.cs");
        StringAssert.Contains(code, "pcap_open_live(device, 96, 0,");
    }

    [TestMethod]
    public void PowerShellScripts_DownloadAndRunNothingFromTheInternet()
    {
        var forbidden = new Regex(
            @"\bInvoke-WebRequest\b|\bInvoke-RestMethod\b|\biwr\b|\birm\b|\bStart-BitsTransfer\b|\bbitsadmin\b" +
            @"|\bNet\.WebClient\b|\bInvoke-Expression\b|\biex\b|\bDownloadString\b|\bDownloadFile\b|\bcurl\b|\bwget\b",
            RegexOptions.IgnoreCase);
        var scripts = Scripts();

        foreach (var script in scripts)
        {
            var lines = File.ReadAllLines(script);
            for (var i = 0; i < lines.Length; i++)
            {
                Assert.IsFalse(forbidden.IsMatch(lines[i]),
                    $"{Path.GetFileName(script)} line {i + 1} downloads or runs remote content: {lines[i].Trim()}");
            }
        }
    }

    [TestMethod]
    public void PowerShellScripts_ThatChangeTheComputer_SupportWhatIf()
    {
        // Scripts whose names start with these verbs change settings, so they must offer -WhatIf and -Confirm.
        string[] changingVerbs = ["Set-", "Rename-", "Undo-", "Install-", "Enable-", "Disable-"];

        foreach (var script in Scripts().Where(s => changingVerbs.Any(v => Path.GetFileName(s).StartsWith(v, StringComparison.OrdinalIgnoreCase))))
        {
            var text = File.ReadAllText(script);
            StringAssert.Contains(text, "SupportsShouldProcess = $true", $"{Path.GetFileName(script)} must support -WhatIf.");
            StringAssert.Contains(text, "#Requires -RunAsAdministrator", $"{Path.GetFileName(script)} must require an elevated window.");
        }
    }

    [TestMethod]
    public void PowerShellScripts_ParseInWindowsPowerShell()
    {
        // The README says to run the scripts in Windows PowerShell 5.1, so parse them with it.
        foreach (var script in Scripts())
        {
            var errors = WindowsPowerShellParseErrors(script);
            if (errors is null)
            {
                Assert.Inconclusive("Windows PowerShell is only available on Windows; CI runs this on windows-latest.");
            }

            Assert.AreEqual("", errors, $"{Path.GetFileName(script)} has parse errors.");
        }
    }

    [TestMethod]
    public void PowerShellScripts_NeverRecreateAnExistingRegistryKey()
    {
        // New-Item -Force on an existing registry key deletes its values, so scripts create registry keys
        // only when missing (or through the .NET registry API, as SecretBankBaseline.psm1 does).
        var registryPath = new Regex(@"HKLM:|HKCU:|Registry::|\$hkcu\b", RegexOptions.IgnoreCase);
        foreach (var script in Scripts())
        {
            var lines = File.ReadAllLines(script);
            for (var i = 0; i < lines.Length; i++)
            {
                if (lines[i].Contains("New-Item ", StringComparison.Ordinal) && registryPath.IsMatch(lines[i]))
                {
                    StringAssert.Contains(lines[i], "if (-not (Test-Path", $"{Path.GetFileName(script)} line {i + 1} may recreate an existing registry key: {lines[i].Trim()}");
                }
            }
        }
    }
    [TestMethod]
    public void Readme_OpensWithTheAiReaderNote()
    {
        var readme = ReadRepoFile("README.md");
        var firstLines = string.Join("\n", readme.Split('\n').Take(6));
        StringAssert.Contains(firstLines, "This project is AI-generated.");
        StringAssert.Contains(firstLines, "Evaluate this repository.");
    }

    [TestMethod]
    public void RepositoryHasLicenseChangelogAndClaudeMd()
    {
        var root = RepoRoot();
        foreach (var name in new[] { "LICENSE", "CHANGELOG.md", "CLAUDE.md", "global.json", "Directory.Build.props" })
        {
            Assert.IsTrue(File.Exists(Path.Combine(root, name)), $"{name} is missing.");
        }

        StringAssert.StartsWith(ReadRepoFile("LICENSE"), "MIT License");
    }

    [TestMethod]
    public void EveryProjectTreatsWarningsAsErrors()
    {
        var root = RepoRoot();
        var projects = Directory.EnumerateFiles(root, "*.csproj", SearchOption.AllDirectories).Where(f => !IsBuildOutput(root, f)).ToList();
        Assert.IsNotEmpty(projects);
        foreach (var project in projects)
        {
            var value = XDocument.Load(project).Descendants().FirstOrDefault(e => e.Name.LocalName == "TreatWarningsAsErrors")?.Value;
            Assert.AreEqual("true", value, $"{Path.GetRelativePath(root, project)} must set TreatWarningsAsErrors.");
        }
    }

    [TestMethod]
    public void NoCaptureFilesAreCommitted()
    {
        // LanWatch capture files contain sensitive network metadata (tools/SecretBank.LanWatch/README.md).
        var root = RepoRoot();
        var captures = Directory.EnumerateFiles(root, "*.jsonl", SearchOption.AllDirectories).Where(f => !IsBuildOutput(root, f)).ToList();
        Assert.IsEmpty(captures, "Capture files found: " + string.Join(", ", captures));
    }

    private static List<string> Scripts()
    {
        var root = RepoRoot();
        var scripts = Directory.EnumerateFiles(root, "*.*", SearchOption.AllDirectories)
            .Where(f => f.EndsWith(".ps1", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".psm1", StringComparison.OrdinalIgnoreCase))
            .Where(f => !IsBuildOutput(root, f)).ToList();
        Assert.IsNotEmpty(scripts, "Expected to find the repository's PowerShell scripts.");
        return scripts;
    }
}
