# CLAUDE.md

<!-- AI-GENERATED: This file was written by Claude (Anthropic). SecretBank is a project built with AI-generated code; see README.md. -->

Guidance for Claude Code, or any AI agent, working in or evaluating this repository.

## Ground rules

- **README.md is the spec.** Every statement in it must be checkable against a script, a tool, a test, or a cited official source. A README statement with nothing behind it is a bug.
- SecretBank is a **guide plus scripts**, not an app. There is no MSIX, no window, and no signing. Releases (when they exist) are tagged zips with SHA-256 hashes.
- **The owner decides; Claude writes.** One task is one branch and one pull request. Merging, release tags, package additions, and changes to workflows or to what a script changes on a computer need the owner's "yes" (see the owner's global instructions).
- **Microsoft NuGet packages only.** Today that is MSTest, in the test project. Enforced by `RepositoryRulesTests`.
- **The tools make no network connections.** LanWatch only reads frames through the locally installed Npcap driver, without promiscuous mode, and never sends packets. Enforced by `RepositoryRulesTests`.
- **Scripts download and run nothing from the internet.** Scripts that change a computer (`Set-`, `Rename-`, `Undo-`, `Install-`, `Enable-`, `Disable-`) must require an elevated window and support `-WhatIf`. Enforced by `RepositoryRulesTests`.
- **Never commit captures, keys, passwords, router exports or backups.** `.jsonl` files are rejected by `RepositoryRulesTests`.
- Never weaken, skip or delete a test to make it pass. Never guess: facts come from the code, a log, or a cited official source.
- Mark AI-written code: a header naming Claude in files Claude writes, and `AI-generated (Claude):` on lines Claude changes in files it didn't write. `Rename-SecretBankComputer.ps1` and the tools were generated earlier by GitHub Copilot and say so; `Set-SecretBankBaseline.ps1` was rewritten by Claude.

## Layout

| Path | What it is |
| --- | --- |
| `README.md` | The spec and the step-by-step guide: hardware checks, Verizon router (1), Netgear (1b, steps N1–N13), vault hardening (2, 13 steps), Edge and Bitwarden (3), setup script, the Ubuntu monitor (5), network tests (6, 6.1–6.14) |
| `CHECKLIST.md` | Printable checklist: every README step in a safe order (A–I), from bare machines to the first bank sign-in |
| `NETWORK-ARCHITECTURE.md` | Interim (Netgear) and future (Netgate) network designs, limits, and verification tests |
| `Set-SecretBankBaseline.ps1` | Applies README steps 2, 3, 5b, 7, 8, 3.2 and 3.3 (optionally 9–11) in one run, after saving `backup.json` and `firewall.wfw` |
| `Undo-SecretBankBaseline.ps1` | Restores every setting from a backup folder made by the current `Set-SecretBankBaseline.ps1` (not SMB1) |
| `SecretBankBaseline.psm1` | Shared by both scripts: the list of registry settings, recording and restoring values, mounting the Bank hive |
| `Rename-SecretBankComputer.ps1` | Renames the local, non-domain computer |
| `tools/SecretBank.LanWatch/` | Windows console tool: passive, bounded capture of frame metadata through Npcap; optional JSONL files with seven-day cleanup |
| `tools/SecretTrace/` | Offline research prototype: per-minute SYN features and a two-state HMM study over two LanWatch sessions |
| `tools/SecretTrace/vendor/SecretModel/` | HMM code copied unmodified from edwest19/SecretModel (MIT; licence included) |
| `tests/SecretBank.Tests/` | MSTest: `LanWatchTests`, `SecretTraceTests`, `RepositoryRulesTests`, `GuideTests`, `BaselineScriptTests` |
| `tests/SecretBank.Tests/Scripts/` | `Test-BaselineModule.ps1` (no admin; own HKCU only) and `Test-BaselineApplyUndo.ps1` (**changes system settings**; run only on GitHub-hosted runners) |
| `.github/workflows/build.yml` | Builds and tests on `windows-latest` for every pull request and push to `main` |
| `SecretBank.slnx`, `Directory.Build.props`, `global.json` | Solution, version (`0.1.0`), .NET 10 SDK selection |
| `CHANGELOG.md`, `LICENSE` | Release notes; MIT licence |

## Build and test

```powershell
cd C:\Users\edwes\source\repos\SecretBank; dotnet test SecretBank.slnx -c Release
```

`PowerShellScripts_ParseInWindowsPowerShell` needs Windows; elsewhere it reports Inconclusive. Nothing in the tests runs a script or changes a setting. Npcap capture is not tested.

## How to evaluate this repository

1. Run the tests (above). Report passed, failed and inconclusive counts and where they ran.
2. Read README.md and NETWORK-ARCHITECTURE.md. For every statement about what a script or tool does, find the code and the test, using the claims map below. Report each as **statement, evidence, verdict** (true / false / not tested).
3. Read both PowerShell scripts in full. Confirm every setting they change is listed in the README, a backup is made first, and nothing is downloaded.
4. Check the cited official links still say what the README relies on (support dates, Edge policy formats, hardware requirements).
5. Report the safety answer plainly: the scripts change local Windows settings only; the tools only read local network frames; nothing contacts the internet.

## README claims map

| README statement | Code | Tests |
| --- | --- | --- |
| Setup script applies steps 2, 3, 5b, 7, 8, 3.2, 3.3 (and 9–11 with switches) after a backup; `-WhatIf` changes nothing; Undo restores the exact previous state | `Set-SecretBankBaseline.ps1`, `Undo-SecretBankBaseline.ps1`, `SecretBankBaseline.psm1` | `BaselineScriptTests.ApplyThenUndo_RestoresEverySetting_OnADisposableRunner` (CI only), `Module_SettingsAndRoundTrip_WithoutAdministratorRights`, `PowerShellScripts_*`. On the T460: **not tested** |
| Setup script refuses differing Edge list values, a machine-wide Edge URL list, or an existing backup folder | `Get-SecretBankListConflicts`, `Test-SecretBankMachineEdgeLock` | `Test-BaselineModule.ps1` (list conflicts), `Test-BaselineApplyUndo.ps1` (existing backup folder). Machine-wide list refusal: **not tested** |
| Rename script refuses domain-joined computers and validates names | `Rename-SecretBankComputer.ps1` | `PowerShellScripts_*`. Behaviour: **not tested** |
| LanWatch is passive: no promiscuous mode, 96-byte snap length, sends nothing | `tools/SecretBank.LanWatch/Npcap.cs` | `LanWatch_OpensTheAdapterWithoutPromiscuousMode`, `ToolsHaveNoNetworkAccess` |
| LanWatch parses ARP, IPv4/IPv6, TCP/UDP ports and flags; no ports from fragments | `PacketSummary.cs` | `LanWatchTests.Describe_*`, `Parse_*` |
| Capture cleanup deletes only matching files older than seven days | `TraceFile.cs` | `TraceFile_WritesStructuredMetadata_AndPurgeDeletesOnlyExpiredSessions` |
| SecretTrace rejects reversed/overlapping sessions, dropped packets, missing end record | `tools/SecretTrace/Session.cs`, `Program.cs` | `SecretTraceTests` |
| Hardware: T460 vault on Windows 10 22H2 + ESU to October 12, 2027; Inspiron 3500 monitor on Ubuntu 24.04; no "Dell"/"Lenovo"/T420 left | README "Hardware", all guide documents | `GuideTests` |
| Vault hardening: 13 numbered steps, one command per block plus a check with the expected result; Bank and Everyday are standard users; firewall logs dropped connections | README section 2 | `GuideTests.VaultSteps_*`, `PowerShellBlocks_HoldExactlyOneLine`, `PowerShellBlocks_ParseInWindowsPowerShell`. What the commands do on a PC: **not tested** |
| Edge: Bank locked by user policies in its own hive (four banks, bitwarden.com, Edge Add-ons, edge://*); Bitwarden forced and Edge password saving off for all accounts; hive loaded then unloaded; registry keys never recreated | README section 3 | `GuideTests.EdgeSection_*`, `PowerShellBlocks_NeverRecreateAnExistingRegistryKey`, `PowerShellBlocks_FormatEachTableOnACombinedCheckLine`. On the T460: **not tested** |
| Monitor: Ubuntu 24.04 installed with disk encryption; ufw denies incoming; passive tcpdump only; SSH accepts only the vault's address and key, SFTP-only, chrooted; the vault pushes its firewall log and opens nothing inbound | README section 5 | `GuideTests.MonitorSection_*`, `BashBlocks_HoldExactlyOneLine`. On the Inspiron: **not tested** |
| Netgear: 13 steps (N1–N13), each menu as named in the WNDR4300v2 user manual (December 2014), with the safe state; stock-firmware limits stated | README section 1b | `GuideTests.NetgearSection_*`. On the router: **not tested** |
| Network tests: 14 numbered tests, each with an expected result; vault-to-Verizon and router-management reachability recorded as gaps | README section 6 | `GuideTests.TestSection_*`, `PowerShellBlocks_*`, `BashBlocks_*`. On the vault and monitor: **not tested** |
| Checklist: links every vault, Edge, Netgear, monitor and test step to a real README heading; profiles before the Edge lock or script, the log key before USB is turned off, tests before the first bank sign-in | `CHECKLIST.md` | `GuideTests.Checklist_*` |
| Microsoft packages only; no network API | all `.csproj`, `tools/` | `RepositoryRulesTests` |

## Known gaps

- The vault (Lenovo T460) cannot run Windows 11 supported; it relies on consumer ESU, which ends October 12, 2027. The README tells the owner to replace it before then.
- The monitor section (README 5) has not been run on the Inspiron or on any Ubuntu machine; its bash commands are checked only for one-line blocks and content. The vault's sftp command is not tested against a server.
- Forced install of the Bitwarden extension may not apply on a Windows 10 PC that is not domain-joined (Microsoft Q&A reports); README 3.4 gives the manual install as a fallback.
- SmartScreen cannot be enforced by policy on this unmanaged PC; the README asks the owner to check it in each account.
- LanWatch is Windows-only and cannot run on the Ubuntu monitor; the monitor cannot see the vault's unicast traffic on the Netgear's switch.
- The setup scripts are tested for real only on a GitHub Windows Server runner (English display names for firewall rule groups), not on Windows 10 or the T460. Undo cannot restore backups made by the earlier Copilot version (`registry-status.xml`).
- The Netgear steps (README 1b) come from the 2014 user manual and have not been checked on the router's current firmware. The manual lists no way to disable IPv6; the stock firmware cannot block the vault from the Verizon network or from the monitor. NETGEAR's support page states no end of security updates for the WNDR4300v2.
- No release workflow or `ReleaseRulesTests` yet.
