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
    public void PowerShellBlocks_HoldExactlyOneLine()
    {
        // The owner copies one command at a time: every ```powershell block is one line (steps joined with ';').
        foreach (var document in Documents)
        {
            foreach (var (line, body) in PowerShellBlocks(ReadRepoFile(document)))
            {
                Assert.HasCount(1, body.Where(l => l.Length > 0), $"{document} line {line}: a PowerShell block must hold exactly one command line.");
            }
        }
    }

    [TestMethod]
    public void PowerShellBlocks_ParseInWindowsPowerShell()
    {
        using var temp = new TempFolder();
        var count = 0;
        foreach (var document in Documents)
        {
            foreach (var (line, body) in PowerShellBlocks(ReadRepoFile(document)))
            {
                var file = temp.PathOf($"block{++count}.ps1");
                File.WriteAllLines(file, body);
                var errors = WindowsPowerShellParseErrors(file);
                if (errors is null)
                {
                    Assert.Inconclusive("Windows PowerShell is only available on Windows; CI runs this on windows-latest.");
                }

                Assert.AreEqual("", errors, $"{document} line {line} does not parse: {string.Join(" ", body)}");
            }
        }

        Assert.IsGreaterThan(30, count, "Expected the guide's PowerShell blocks.");
    }

    [TestMethod]
    public void VaultSteps_AreNumbered_AndSteps1To12EachHaveACheck()
    {
        var readme = ReadRepoFile("README.md").Replace("\r\n", "\n");
        var start = readme.IndexOf("## 2. Harden the vault", StringComparison.Ordinal);
        var end = readme.IndexOf("## 3. ", start, StringComparison.Ordinal);
        Assert.IsGreaterThan(0, start);
        var section = readme[start..end];
        var steps = Regex.Split(section, @"\n### Step ").Skip(1).ToArray();

        Assert.HasCount(13, steps, "Expected steps 1 to 13.");
        for (var i = 0; i < steps.Length; i++)
        {
            StringAssert.StartsWith(steps[i], $"{i + 1}. ");
            if (i < 12)
            {
                StringAssert.Contains(steps[i], "Check", $"Step {i + 1} has no check.");
                StringAssert.Contains(steps[i], "Expect", $"Step {i + 1} does not say what to expect.");
            }
        }
    }

    [TestMethod]
    public void VaultSteps_CreateStandardBankAndEverydayAccounts_AndLogDroppedConnections()
    {
        var readme = ReadRepoFile("README.md");
        StringAssert.Contains(readme, "New-LocalUser -Name Bank ");
        StringAssert.Contains(readme, "New-LocalUser -Name Everyday ");
        StringAssert.Contains(readme, "Add-LocalGroupMember -Group Users -Member Bank, Everyday");
        Assert.DoesNotContain("-Group Administrators -Member", readme, "The Bank and Everyday accounts must stay standard users.");
        StringAssert.Contains(readme, "-DefaultInboundAction Block -LogBlocked True");
    }

    [TestMethod]
    public void LanWatchReadme_SaysItDoesNotRunOnTheUbuntuMonitor()
    {
        StringAssert.Contains(ReadRepoFile("tools", "SecretBank.LanWatch", "README.md"), "it does not run on the Ubuntu monitor");
        StringAssert.Contains(ReadRepoFile("README.md"), "so it does not run on the Ubuntu monitor");
    }
}
