// ============================================================================
// Copyright (c) 2026 Edwin West. Licensed under the MIT License (see LICENSE).
// AI-GENERATED CODE: This file was written by Claude (Anthropic).
// SecretBank is a project built with AI-generated code; see README.md.
// ============================================================================
using System.Text.RegularExpressions;
using static SecretBank.Tests.TestHelper;

namespace SecretBank.Tests;

/// <summary>
/// Keeps the guide's documents in step with the owner's hardware (README "Hardware"): the vault is a
/// Lenovo ThinkPad T460 on Windows 10 22H2 with consumer ESU, the monitor a Dell Inspiron 3500 on Ubuntu.
/// </summary>
[TestClass]
public sealed class GuideTests
{
    private static readonly string[] Documents =
    [
        "README.md",
        "NETWORK-ARCHITECTURE.md",
        Path.Combine("tools", "SecretBank.LanWatch", "README.md"),
        Path.Combine("tools", "SecretTrace", "README.md"),
    ];

    [TestMethod]
    public void Readme_HardwareTable_NamesTheVaultAndMonitor()
    {
        var readme = ReadRepoFile("README.md");
        StringAssert.Contains(readme, "## Hardware");
        StringAssert.Contains(readme, "| Vault (banking computer) | Lenovo ThinkPad T460");
        StringAssert.Contains(readme, "| Monitor | Dell Inspiron 3500");
        StringAssert.Contains(readme, "Ubuntu 24.04 LTS");
        StringAssert.Contains(readme, "`BANK-VAULT`");
        StringAssert.Contains(readme, "`bank-monitor`");
    }

    [TestMethod]
    public void Readme_StatesTheEsuEndDate_AndTheReplacementDeadline()
    {
        // Consumer ESU end date from https://www.microsoft.com/en-us/windows/extended-security-updates (checked 2026-12-14).
        var readme = ReadRepoFile("README.md");
        StringAssert.Contains(readme, "through **October 12, 2027**");
        StringAssert.Contains(readme, "Plan to replace the vault with a Windows 11 computer before October 12, 2027.");
    }

    [TestMethod]
    public void Documents_NoLongerMentionTheOldHardware()
    {
        foreach (var document in Documents)
        {
            var text = ReadRepoFile(document);
            Assert.DoesNotContain("T420", text, $"{document} still mentions the ThinkPad T420.");
            Assert.DoesNotContain("Lenovo's", text, $"{document} still calls the vault 'the Lenovo'.");
        }
    }

    [TestMethod]
    public void Documents_CallTheWindowsCaptureComputerByRole_NotDell()
    {
        // "Dell" is only allowed where it names the monitor's model, or inside an AI-generated note.
        var allowed = new Regex(@"Dell Inspiron 3500|<!--.*?-->");
        foreach (var document in Documents)
        {
            var lines = ReadRepoFile(document).Split('\n');
            for (var i = 0; i < lines.Length; i++)
            {
                Assert.DoesNotContain("Dell", allowed.Replace(lines[i], ""), $"{document} line {i + 1} still says 'Dell': {lines[i].Trim()}");
            }
        }
    }

    [TestMethod]
    public void LanWatchReadme_SaysItDoesNotRunOnTheUbuntuMonitor()
    {
        StringAssert.Contains(ReadRepoFile("tools", "SecretBank.LanWatch", "README.md"), "it does not run on the Ubuntu monitor");
        StringAssert.Contains(ReadRepoFile("README.md"), "so it does not run on the Ubuntu monitor");
    }
}
