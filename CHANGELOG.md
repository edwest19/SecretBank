# Changelog

All notable changes to SecretBank are recorded here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/). Versions follow [Semantic Versioning](https://semver.org/).

## [Unreleased]

### Added

- `CLAUDE.md`, `LICENSE` (MIT), this changelog, and the AI-reader note at the top of `README.md`.
- `SecretBank.slnx`, `Directory.Build.props` (version `0.1.0`) and `global.json`.
- `tests/SecretBank.Tests`, an MSTest project. It holds every check from the old console test program, and `RepositoryRulesTests`: Microsoft packages only, no network API in the tools, LanWatch opens the adapter without promiscuous mode, scripts download nothing and support `-WhatIf`, scripts parse in Windows PowerShell 5.1, no capture files committed.
- `.github/workflows/build.yml`: builds and tests on `windows-latest` for every pull request and push to `main`.

### Changed

- README "Hardware" replaces the old ThinkPad bullet: the vault is a Lenovo ThinkPad T460 on Windows 10 22H2 with consumer ESU (to October 12, 2027; replace it before then), and the monitor is a Dell Inspiron 3500 on Ubuntu 24.04 LTS. It adds one check command per step for processor, Windows version, TPM, Secure Boot, virtualization-based security and ESU, and Ubuntu commands for the monitor.
- Every guide document now says "vault" and "monitor" (or "capture computer" for LanWatch, which needs Windows) instead of "Lenovo" and "Dell". README and LanWatch's README say LanWatch does not run on the Ubuntu monitor. Computer naming has a one-command-per-step vault part and an Ubuntu `hostnamectl` part.
- `GuideTests` locks the hardware table, the ESU date, and the removal of the old names.

### Removed

- `tests/SecretBank.LanWatch.Tests`, the console test program. Its checks moved unchanged into `tests/SecretBank.Tests` (`LanWatchTests`, `SecretTraceTests`).
