# Changelog

All notable changes to SecretBank are recorded here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/). Versions follow [Semantic Versioning](https://semver.org/).

## [Unreleased]

### Added

- Bank Edge allowlist entries 8 to 13 (`google.com/recaptcha`, `gstatic.com/recaptcha`, `paypalobjects.com`, `hcaptcha.com`, `arkoselabs.com`, `recaptcha.net`) so PayPal sign-in's security check works, with README notes on silent subresource blocking and the Bank hive.
- `CLAUDE.md`, `LICENSE` (MIT), this changelog, and the AI-reader note at the top of `README.md`.
- `SecretBank.slnx`, `Directory.Build.props` (version `0.1.0`) and `global.json`.
- `tests/SecretBank.Tests`, an MSTest project. It holds every check from the old console test program, and `RepositoryRulesTests`: Microsoft packages only, no network API in the tools, LanWatch opens the adapter without promiscuous mode, scripts download nothing and support `-WhatIf`, scripts parse in Windows PowerShell 5.1, no capture files committed.
- `.github/workflows/build.yml`: builds and tests on `windows-latest` for every pull request and push to `main`.

### Changed

- README and `NETWORK-ARCHITECTURE.md` describe the end state only: Verizon section uses `mynetworksettings.com`, a wired-only installation and a role-only device table (`HOME-MONITOR`, `BANK-MONITOR`, `BANK-GATE`, `BANK-VAULT`); the Netgear section was removed.

- README "Hardware" replaces the old ThinkPad bullet: the vault is a Lenovo ThinkPad T460 on Windows 10 22H2 with consumer ESU (to October 12, 2027; replace it before then), and the monitor is a Dell Inspiron 3500 on Ubuntu 24.04 LTS. It adds one check command per step for processor, Windows version, TPM, Secure Boot, virtualization-based security and ESU, and Ubuntu commands for the monitor.
- Every guide document now says "vault" and "monitor" (or "capture computer" for LanWatch, which needs Windows) instead of "Lenovo" and "Dell". README and LanWatch's README say LanWatch does not run on the Ubuntu monitor. Computer naming has a one-command-per-step vault part and an Ubuntu `hostnamectl` part.
- `GuideTests` locks the hardware table, the ESU date, and the removal of the old names.
- README section 2 is now "Harden the vault": 13 numbered steps, each with one PowerShell command per block, a check command and the result to expect, and an Undo where the step changes behaviour. It covers administrator, Bank and Everyday accounts; UAC; screen lock; BitLocker with a paper recovery key; Defender (PUA and network protection, Tamper Protection); memory integrity; the firewall (Public profile, default inbound block, logging dropped connections, sharing/discovery/Remote Desktop rules off); Remote Desktop, Remote Assistance and SMB1 off; Wi-Fi off; optional printing and USB-drive blocks; updates and firmware; a final restart and recheck.
- The README marks `Set-SecretBankBaseline.ps1` "do not run yet", because it locks Edge for every account.
- Every PowerShell block in the guide holds one command line, and `GuideTests` checks each parses in Windows PowerShell 5.1. LanWatch's README build/list/capture block is split into three.

- README section 3 is now "Edge and Bitwarden". It replaces the machine-wide four-site lock: only the **Bank** account is locked, by user policies written into its own registry hive (four banks, `bitwarden.com`, the Edge Add-ons site, `edge://*`; extensions other than Bitwarden blocked; no developer tools, Edge sign-in or dangerous downloads). **Everyday** has normal Edge. Every account gets the Bitwarden extension (forced install, with a manual fallback) and has Edge password saving off. Adds Bitwarden two-step login and the optional desktop app (`winget`, Everyday only), checks from inside the Bank account, a test that Bank cannot change its policies, and Undo.
- Guide commands create a registry key only when it is missing; `New-Item -Force` on an existing key deletes its values. Vault step 11 is changed the same way.
- Combined check lines format each table, so Windows PowerShell shows all of them.

- `Set-SecretBankBaseline.ps1` is rewritten to match README sections 2 and 3. It no longer sets a machine-wide Edge URL lock; it applies steps 2, 3, 5b, 7, 8, 3.2 and the Bank account's lock (3.3), with `-DisableWiFi`, `-DisablePrinting` and `-DenyRemovableStorage` for steps 9–11. It refuses to run over a machine-wide Edge URL list, differing Edge list values, or an existing backup folder. Its backup is now `backup.json` (every previous value) plus `firewall.wfw`.
- README "Setup script" replaces "Optional setup script" and "Recovery": what the script covers, how to copy it to the vault by USB (no execution-policy bypass), preview, run and undo.

- README section 5 "The monitor (Ubuntu on the Inspiron 3500)": install Ubuntu 24.04 LTS from a hash-checked ISO with disk encryption, updates, `ufw` (deny incoming), Wi-Fi off, passive `tcpdump` watching (ARP, the vault's visible traffic, connection attempts to the monitor), and receiving the vault's firewall log. The vault **sends** the log over SFTP with its own key; the monitor accepts SSH only from the vault's address, keys only, SFTP-only, locked into `/srv/vaultlog`. Adds `awk` commands to count and list dropped connections. Every bash block is one line, and `GuideTests` checks that, the SSH limits, and that no step scans or opens the vault to inbound connections.

- README section 1b "Set up the Netgear WNDR4300v2": 13 numbered steps (wiring, sign-in, firmware, password, router mode, LAN and reservations, Wi-Fi and WPS PIN off, UPnP off, remote management off, no port forwards, WAN Setup, IPv6, backup), with each menu as named in the WNDR4300v2 user manual, and what stock firmware cannot do.
- README section 6 "Test the network": 14 tests for the vault, the monitor, the Verizon side and Wi-Fi, one command each with the expected result; known weaknesses are recorded as gaps. NETWORK-ARCHITECTURE.md points to both sections.

- `CHECKLIST.md`: one printable checklist, parts A–I, from bare machines to the first bank sign-in, linking each README step, with space for results. It puts the Bank and Everyday profiles before the Edge lock or setup script, the log key's USB copy before step 11, and the network tests before the first bank sign-in. `GuideTests` checks every link resolves to a README heading, every step is covered, and that order.

### Added (setup script)

- `Undo-SecretBankBaseline.ps1` restores every setting from a backup folder, and `SecretBankBaseline.psm1` holds the shared settings list and helpers.
- `BaselineScriptTests`: a module test that needs no admin rights (settings list; record, set and restore on a throwaway HKCU key), and an apply/`-WhatIf`/undo test that runs only on GitHub-hosted runners and checks Undo restores the exact snapshot.
- `RepositoryRulesTests` checks `.psm1` files too, and refuses `New-Item` on a registry path without a `Test-Path` guard.

### Removed

- `tests/SecretBank.LanWatch.Tests`, the console test program. Its checks moved unchanged into `tests/SecretBank.Tests` (`LanWatchTests`, `SecretTraceTests`).
