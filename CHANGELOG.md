# Changelog

All notable changes to SecretBank are recorded here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/). Versions follow [Semantic Versioning](https://semver.org/).

## [Unreleased]

### Added

- `CLAUDE.md`, `LICENSE` (MIT), this changelog, and the AI-reader note at the top of `README.md`.
- `SecretBank.slnx`, `Directory.Build.props` (version `0.1.0`) and `global.json`.
- `tests/SecretBank.Tests`, an MSTest project. It holds every check from the old console test program, and `RepositoryRulesTests`: Microsoft packages only, no network API in the tools, LanWatch opens the adapter without promiscuous mode, scripts download nothing and support `-WhatIf`, scripts parse in Windows PowerShell 5.1, no capture files committed.
- `.github/workflows/build.yml`: builds and tests on `windows-latest` for every pull request and push to `main`.

### Removed

- `tests/SecretBank.LanWatch.Tests`, the console test program. Its checks moved unchanged into `tests/SecretBank.Tests` (`LanWatchTests`, `SecretTraceTests`).
