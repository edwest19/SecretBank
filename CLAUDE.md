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
- Mark AI-written code: a header naming Claude in files Claude writes, and `AI-generated (Claude):` on lines Claude changes in files it didn't write. The two PowerShell scripts and the tools were generated earlier by GitHub Copilot and say so.

## Layout

| Path | What it is |
| --- | --- |
| `README.md` | The spec and the step-by-step guide: hardware checks, router, vault hardening (13 steps), Edge, monitoring |
| `NETWORK-ARCHITECTURE.md` | Interim (Netgear) and future (Netgate) network designs, limits, and verification tests |
| `Set-SecretBankBaseline.ps1` | Applies the Windows baseline on the banking computer (spooler, USB storage, UAC, firewall, Edge URL lists), with a backup first |
| `Rename-SecretBankComputer.ps1` | Renames the local, non-domain computer |
| `tools/SecretBank.LanWatch/` | Windows console tool: passive, bounded capture of frame metadata through Npcap; optional JSONL files with seven-day cleanup |
| `tools/SecretTrace/` | Offline research prototype: per-minute SYN features and a two-state HMM study over two LanWatch sessions |
| `tools/SecretTrace/vendor/SecretModel/` | HMM code copied unmodified from edwest19/SecretModel (MIT; licence included) |
| `tests/SecretBank.Tests/` | MSTest: `LanWatchTests`, `SecretTraceTests`, `RepositoryRulesTests`, `GuideTests` |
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
| Baseline script backs up first, then disables spooler, denies removable storage, sets UAC, firewall default-inbound block, Edge URL lists | `Set-SecretBankBaseline.ps1` | `PowerShellScripts_*` (parse, no download, `-WhatIf`). Behaviour itself: **not tested** |
| Baseline refuses conflicting existing Edge list values | `Set-SecretBankBaseline.ps1` `Assert-CompatibleList` | **not tested** |
| Rename script refuses domain-joined computers and validates names | `Rename-SecretBankComputer.ps1` | `PowerShellScripts_*`. Behaviour: **not tested** |
| LanWatch is passive: no promiscuous mode, 96-byte snap length, sends nothing | `tools/SecretBank.LanWatch/Npcap.cs` | `LanWatch_OpensTheAdapterWithoutPromiscuousMode`, `ToolsHaveNoNetworkAccess` |
| LanWatch parses ARP, IPv4/IPv6, TCP/UDP ports and flags; no ports from fragments | `PacketSummary.cs` | `LanWatchTests.Describe_*`, `Parse_*` |
| Capture cleanup deletes only matching files older than seven days | `TraceFile.cs` | `TraceFile_WritesStructuredMetadata_AndPurgeDeletesOnlyExpiredSessions` |
| SecretTrace rejects reversed/overlapping sessions, dropped packets, missing end record | `tools/SecretTrace/Session.cs`, `Program.cs` | `SecretTraceTests` |
| Hardware: T460 vault on Windows 10 22H2 + ESU to October 12, 2027; Inspiron 3500 monitor on Ubuntu 24.04; no "Dell"/"Lenovo"/T420 left | README "Hardware", all guide documents | `GuideTests` |
| Vault hardening: 13 numbered steps, one command per block plus a check with the expected result; Bank and Everyday are standard users; firewall logs dropped connections | README section 2 | `GuideTests.VaultSteps_*`, `PowerShellBlocks_HoldExactlyOneLine`, `PowerShellBlocks_ParseInWindowsPowerShell`. What the commands do on a PC: **not tested** |
| Edge: Bank locked by user policies in its own hive (four banks, bitwarden.com, Edge Add-ons, edge://*); Bitwarden forced and Edge password saving off for all accounts; hive loaded then unloaded; registry keys never recreated | README section 3 | `GuideTests.EdgeSection_*`, `PowerShellBlocks_NeverRecreateAnExistingRegistryKey`, `PowerShellBlocks_FormatEachTableOnACombinedCheckLine`. On the T460: **not tested** |
| Microsoft packages only; no network API | all `.csproj`, `tools/` | `RepositoryRulesTests` |

## Known gaps

- The vault (Lenovo T460) cannot run Windows 11 supported; it relies on consumer ESU, which ends October 12, 2027. The README tells the owner to replace it before then.
- The Ubuntu monitor's own setup steps are not written yet (planned: `feature/ubuntu-monitor`).
- `Set-SecretBankBaseline.ps1` still sets the four-site Edge lock for every account (machine policy). The README says not to run it; planned fix: `fix/baseline-script`.
- Forced install of the Bitwarden extension may not apply on a Windows 10 PC that is not domain-joined (Microsoft Q&A reports); README 3.4 gives the manual install as a fallback.
- SmartScreen cannot be enforced by policy on this unmanaged PC; the README asks the owner to check it in each account.
- LanWatch is Windows-only and cannot run on the Ubuntu monitor; the monitor cannot see the vault's unicast traffic on the Netgear's switch.
- No undo script; recovery is manual (README "Recovery").
- The scripts' behaviour has no automated test; it is checked only by running them on a Windows PC.
- No release workflow or `ReleaseRulesTests` yet.
