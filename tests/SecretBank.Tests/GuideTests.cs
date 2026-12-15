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
        "CHECKLIST.md", // AI-generated (Claude): the printable checklist is checked too.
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

    // Bitwarden's Edge Add-ons ID and update URL, from https://bitwarden.com/help/deploy-browser-extensions-with-intune/ (checked 2026-12-14).
    private const string BitwardenEdgeId = "jbkfoedolllekgbhcbcoahefnbanhhlh";

    [TestMethod]
    public void EdgeSection_LocksOnlyTheBankAccount_WithTheAgreedAllowlist()
    {
        var readme = ReadRepoFile("README.md");
        StringAssert.Contains(readme, "## 3. Edge and Bitwarden");

        // The Bank lock is a user policy in the Bank hive, never a machine policy that would lock every account.
        StringAssert.Contains(readme, @"Registry::HKEY_USERS\SecretBankBank\Software\Policies\Microsoft\Edge\URLBlocklist'; if (-not (Test-Path $k)) { New-Item $k -Force | Out-Null }; Set-ItemProperty $k '1' '*'");
        Assert.DoesNotContain(@"HKLM:\SOFTWARE\Policies\Microsoft\Edge\URLBlocklist", readme);
        Assert.DoesNotContain(@"HKLM:\SOFTWARE\Policies\Microsoft\Edge\URLAllowlist", readme);

        StringAssert.Contains(readme,
            "foreach ($u in 'chase.com', 'schwab.com', 'paypal.com', 'americanexpress.com', 'bitwarden.com', 'microsoftedge.microsoft.com', 'edge://*')");
        StringAssert.Contains(readme, "Set-ItemProperty $k DeveloperToolsAvailability 2; Set-ItemProperty $k BrowserSignin 0; Set-ItemProperty $k DownloadRestrictions 1");
    }

    [TestMethod]
    public void EdgeSection_ForcesBitwardenForEveryAccount_AndAllowsItInBank()
    {
        var readme = ReadRepoFile("README.md");
        StringAssert.Contains(readme, @"HKLM:\SOFTWARE\Policies\Microsoft\Edge\ExtensionInstallForcelist");
        StringAssert.Contains(readme, $"'{BitwardenEdgeId};https://edge.microsoft.com/extensionwebstorebase/v1/crx'");
        StringAssert.Contains(readme, $"Set-ItemProperty \"$k\\ExtensionInstallAllowlist\" '1' '{BitwardenEdgeId}'");
        StringAssert.Contains(readme, "Set-ItemProperty \"$k\\ExtensionInstallBlocklist\" '1' '*'");
        StringAssert.Contains(readme, "PasswordManagerEnabled 0");
        StringAssert.Contains(readme, "winget install --id Bitwarden.Bitwarden --exact --source winget");
    }

    [TestMethod]
    public void EdgeSection_LoadsAndUnloadsTheBankHive()
    {
        var readme = ReadRepoFile("README.md");
        var load = readme.IndexOf(@"reg load HKU\SecretBankBank C:\Users\Bank\NTUSER.DAT", StringComparison.Ordinal);
        var unload = readme.IndexOf(@"[gc]::Collect(); reg unload HKU\SecretBankBank", StringComparison.Ordinal);
        Assert.IsGreaterThan(0, load, "The Bank hive is never loaded.");
        Assert.IsGreaterThan(load, unload, "The Bank hive must be unloaded after it is loaded.");
        StringAssert.Contains(readme, "Do not sign in to Bank until this succeeds");
    }

    [TestMethod]
    public void PowerShellBlocks_NeverRecreateAnExistingRegistryKey()
    {
        // New-Item -Force on an existing registry key deletes its values (checked on Windows PowerShell 5.1),
        // so every New-Item in the guide must run only when the key is missing.
        foreach (var document in Documents)
        {
            foreach (var (line, body) in PowerShellBlocks(ReadRepoFile(document)))
            {
                foreach (var command in body.Where(l => l.Contains("New-Item ", StringComparison.Ordinal)))
                {
                    var guarded = Regex.Matches(command, @"if \(-not \(Test-Path [^)]+\)\) \{ New-Item ").Count;
                    var all = Regex.Matches(command, @"New-Item ").Count;
                    Assert.AreEqual(all, guarded, $"{document} line {line}: New-Item must be guarded by Test-Path: {command}");
                }
            }
        }
    }

    [TestMethod]
    public void PowerShellBlocks_FormatEachTableOnACombinedCheckLine()
    {
        // Windows PowerShell drops the second table when two Get- statements share a line unless each is
        // formatted (seen on Edwin's PC, 2026-12-14). Every Get- statement on such a line ends in Format-Table.
        foreach (var document in Documents)
        {
            foreach (var (line, body) in PowerShellBlocks(ReadRepoFile(document)))
            {
                var statements = body.SelectMany(l => Regex.Split(l, @"; (?=Get-)")).Where(s => s.StartsWith("Get-", StringComparison.Ordinal)).ToArray();
                if (statements.Length < 2)
                {
                    continue;
                }

                foreach (var statement in statements)
                {
                    StringAssert.EndsWith(statement.TrimEnd(), "| Format-Table -AutoSize", $"{document} line {line}: each part of a combined check needs Format-Table: {statement}");
                }
            }
        }
    }

    [TestMethod]
    public void BashBlocks_HoldExactlyOneLine()
    {
        var count = 0;
        foreach (var document in Documents)
        {
            foreach (var (line, body) in FencedBlocks(ReadRepoFile(document), "bash"))
            {
                count++;
                Assert.HasCount(1, body.Where(l => l.Length > 0), $"{document} line {line}: a bash block must hold exactly one command line.");
            }
        }

        Assert.IsGreaterThan(15, count, "Expected the monitor section's bash blocks.");
    }

    private static string MonitorSection() => ReadmeSection("## 5. The monitor (Ubuntu on the Inspiron 3500)");

    private static string ReadmeSection(string heading)
    {
        var readme = ReadRepoFile("README.md").Replace("\r\n", "\n");
        var start = readme.IndexOf(heading + "\n", StringComparison.Ordinal);
        Assert.IsGreaterThan(0, start, $"README has no section '{heading}'.");
        var end = readme.IndexOf("\n## ", start + 5, StringComparison.Ordinal);
        return readme[start..end];
    }

    /// <summary>GitHub's heading anchor: lower case, punctuation removed, spaces to hyphens.</summary>
    private static string Anchor(string heading) =>
        new string(heading.Trim().ToLowerInvariant().Where(c => char.IsLetterOrDigit(c) || c is ' ' or '-').ToArray()).Replace(' ', '-');

    [TestMethod]
    public void Checklist_EveryReadmeLinkPointsToARealHeading()
    {
        var readme = ReadRepoFile("README.md").Replace("\r\n", "\n");
        var anchors = readme.Split('\n').Where(l => l.StartsWith("## ", StringComparison.Ordinal) || l.StartsWith("### ", StringComparison.Ordinal))
            .Select(l => Anchor(l.TrimStart('#'))).ToHashSet();
        var links = System.Text.RegularExpressions.Regex.Matches(ReadRepoFile("CHECKLIST.md"), @"\(README\.md#([^)]+)\)").Select(m => m.Groups[1].Value).ToArray();
        Assert.IsGreaterThan(30, links.Length, "Expected the checklist to link its steps.");
        foreach (var link in links)
        {
            Assert.Contains(link, anchors, $"CHECKLIST.md links to README.md#{link}, which is not a heading.");
        }
    }

    [TestMethod]
    public void Checklist_CoversEveryStep_InASafeOrder()
    {
        var checklist = ReadRepoFile("CHECKLIST.md").Replace("\r\n", "\n");
        var required = Enumerable.Range(1, 13).Select(n => $"step-{n}-")
            .Concat(new[] { "step-31-", "step-32-", "step-33-", "step-34-", "step-35-", "step-51-", "step-52-", "step-53-", "step-54-", "step-55-", "step-56-", "step-57-" })
            .Concat(new[] { "#hardware", "#1-harden-the-verizon-cr1000a", "#1b-set-up-the-netgear-wndr4300v2", "#computer-names-and-lan-monitoring", "#setup-script-instead-of-typing-the-steps", "#4-safe-banking-routine", "#6-test-the-network" });
        foreach (var anchor in required)
        {
            StringAssert.Contains(checklist, anchor.StartsWith('#') ? $"(README.md{anchor})" : $"(README.md#{anchor}", $"The checklist does not link {anchor}.");
        }

        foreach (var item in Enumerable.Range(1, 13).Select(n => $"N{n} ").Concat(Enumerable.Range(1, 14).Select(n => $"6.{n} ")))
        {
            StringAssert.Contains(checklist, item, $"The checklist does not list {item.Trim()}.");
        }

        int At(string text)
        {
            var at = checklist.IndexOf(text, StringComparison.Ordinal);
            Assert.IsGreaterThanOrEqualTo(0, at, $"'{text}' is missing from the checklist.");
            return at;
        }

        // The Bank and Everyday profiles exist before the Edge lock or the script needs them.
        Assert.IsLessThan(At("(README.md#step-33-"), At("(README.md#step-31-"));
        Assert.IsLessThan(At("Or the [setup script]"), At("(README.md#step-31-"));
        // The log key leaves the vault by USB before step 11 turns USB drives off.
        Assert.IsLessThan(At("(README.md#step-11-"), At("5.6h and 5.6i"));
        // Hardening and tests come before the first bank sign-in.
        Assert.IsLessThan(At("## H. First bank sign-in"), At("## G. Test the network"));
        Assert.IsLessThan(At("## G. Test the network"), At("## E. Vault"));
    }

    [TestMethod]
    public void NetgearSection_HasThirteenStepsInOrder()
    {
        var netgear = ReadmeSection("## 1b. Set up the Netgear WNDR4300v2");
        var last = -1;
        for (var n = 1; n <= 13; n++)
        {
            var at = netgear.IndexOf($"**N{n}. ", StringComparison.Ordinal);
            Assert.IsGreaterThan(last, at, $"Step N{n} is missing or out of order.");
            last = at;
        }

        Assert.DoesNotContain("**N14. ", netgear);
    }

    [TestMethod]
    public void NetgearSection_NamesEachMenuFromTheManual_AndTheSafeState()
    {
        var netgear = ReadmeSection("## 1b. Set up the Netgear WNDR4300v2");
        foreach (var text in new[]
                 {
                     // Menu paths as written in the WNDR4300v2 user manual (December 2014).
                     "**ADVANCED > Administration > Firmware Update**", "**ADVANCED > Administration > Set Password**",
                     "**ADVANCED > Advanced Setup > Wireless AP**", "**ADVANCED > Setup > LAN Setup**",
                     "**ADVANCED > Advanced Setup > Wireless Settings**", "**ADVANCED > Advanced Setup > UPnP**",
                     "**ADVANCED > Advanced Setup > Remote Management**", "**ADVANCED > Advanced Setup > Port Forwarding/Port Triggering**",
                     "**ADVANCED > Setup > WAN Setup**", "**ADVANCED > Advanced Setup > IPv6**", "**ADVANCED > Administration > Backup Settings**",
                     // The safe state of each setting.
                     "Make sure **Enable Access Point Mode** is **cleared**", "clear **Enable Wireless Router Radio**",
                     "clear **Enable Router's PIN**", "clear **Turn UPnP On**", "make sure **Turn Remote Management On** is cleared",
                     "**Default DMZ Server**: cleared", "**Respond to Ping on Internet Port**: cleared", "**NAT Filtering**: **Secured**",
                     "lists must be empty", "Never put it in this repository.",
                 })
        {
            StringAssert.Contains(netgear, text);
        }

        StringAssert.Contains(netgear, "no rule to stop the vault from reaching the Verizon router", "The section must state the stock firmware's limits.");
    }

    [TestMethod]
    public void TestSection_EachTestHasAnExpectedResult_AndGapsAreNamed()
    {
        var tests = ReadmeSection("## 6. Test the network");
        var paragraphs = tests.Split("**6.", StringSplitOptions.None).Skip(1).ToArray();
        Assert.HasCount(14, paragraphs, "Expected tests 6.1 to 6.14.");
        for (var i = 0; i < paragraphs.Length; i++)
        {
            StringAssert.StartsWith(paragraphs[i], $"{i + 1} ", $"Test 6.{i + 1} is out of order.");
            StringAssert.Contains(paragraphs[i], "Expect", $"Test 6.{i + 1} has no expected result.");
        }

        // The interim design's known weaknesses are recorded as gaps, not passed.
        StringAssert.Contains(paragraphs[5], "Record it as a gap", "6.6 (vault to Verizon router) must be recorded as a gap.");
        StringAssert.Contains(paragraphs[11], "Record it as a gap", "6.12 (router management page) must be recorded as a gap.");
        StringAssert.Contains(tests, "they do not prove the network is isolated");
    }

    [TestMethod]
    public void MonitorSection_VaultSendsTheLog_AndOpensNothingInbound()
    {
        // The vault pushes its log; no step opens an inbound port or service on the vault.
        Assert.DoesNotContain("New-NetFirewallRule", ReadRepoFile("README.md"), "The guide must not add inbound firewall rules on the vault.");
        Assert.DoesNotContain("Enable-NetFirewallRule", ReadRepoFile("README.md"));
        var monitor = MonitorSection();
        StringAssert.Contains(monitor, "| sftp -i \"$env:USERPROFILE\\.ssh\\secretbank_vaultlog\" -b - vaultlog@192.168.20.11");
        StringAssert.Contains(monitor, "Copy-Item \"$env:USERPROFILE\\.ssh\\secretbank_vaultlog.pub\" E:\\");
        Assert.DoesNotContain("Copy-Item \"$env:USERPROFILE\\.ssh\\secretbank_vaultlog\" ", monitor, "Only the public key may leave the vault.");
    }

    [TestMethod]
    public void MonitorSection_SshAcceptsOnlyTheVaultsKey_ForFileTransferOnly()
    {
        var monitor = MonitorSection();
        foreach (var line in new[]
                 {
                     "PasswordAuthentication no", "KbdInteractiveAuthentication no", "PermitRootLogin no", "AllowUsers vaultlog",
                     "Match User vaultlog", "ForceCommand internal-sftp -d /", "ChrootDirectory /srv/vaultlog", "AllowTcpForwarding no",
                 })
        {
            StringAssert.Contains(monitor, line);
        }

        StringAssert.Contains(monitor, "sudo ufw default deny incoming");
        StringAssert.Contains(monitor, "sudo ufw allow from 192.168.20.10 to any port 22 proto tcp");
        Assert.DoesNotContain("ufw allow 22", monitor);
        Assert.DoesNotContain("ufw allow ssh", monitor);
        StringAssert.Contains(monitor, "sudo chown root:root /srv/vaultlog");
    }

    [TestMethod]
    public void MonitorSection_OnlyListens_NeverScans()
    {
        var monitor = MonitorSection();
        foreach (var active in new[] { "nmap", "arp-scan", "ping ", "masscan", "hping" })
        {
            Assert.DoesNotContain(active, monitor, $"The monitor section must not send probes ({active}).");
        }

        StringAssert.Contains(monitor, "sudo tcpdump -i enp1s0 -n -e arp");
        StringAssert.Contains(monitor, "It does **not** see the vault's traffic to banks or to the internet.");
    }

    [TestMethod]
    public void LanWatchReadme_SaysItDoesNotRunOnTheUbuntuMonitor()
    {
        StringAssert.Contains(ReadRepoFile("tools", "SecretBank.LanWatch", "README.md"), "it does not run on the Ubuntu monitor");
        StringAssert.Contains(ReadRepoFile("README.md"), "so it does not run on the Ubuntu monitor");
    }
}
