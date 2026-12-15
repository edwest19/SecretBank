// ============================================================================
// Copyright (c) 2026 Edwin West. Licensed under the MIT License (see LICENSE).
// AI-GENERATED CODE: This file was written by Claude (Anthropic).
// SecretBank is a project built with AI-generated code; see README.md.
// ============================================================================
using static SecretBank.Tests.TestHelper;

namespace SecretBank.Tests;

/// <summary>
/// Set-SecretBankBaseline.ps1, Undo-SecretBankBaseline.ps1 and SecretBankBaseline.psm1 (README "Setup script").
/// </summary>
[TestClass]
public sealed class BaselineScriptTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public void Module_SettingsAndRoundTrip_WithoutAdministratorRights()
    {
        // Uses only a throwaway key in the current user's own registry hive, deleted afterwards.
        var result = RunWindowsPowerShellFile(
            Path.Combine(RepoRoot(), "tests", "SecretBank.Tests", "Scripts", "Test-BaselineModule.ps1"),
            "-ModulePath", Path.Combine(RepoRoot(), "SecretBankBaseline.psm1"));
        if (result is null)
        {
            Assert.Inconclusive("Windows PowerShell is only available on Windows; CI runs this on windows-latest.");
        }

        Assert.AreEqual(0, result.Value.ExitCode, result.Value.Output);
        StringAssert.Contains(result.Value.Output, "Baseline module checks passed.");
    }

    [TestMethod]
    public void ApplyThenUndo_RestoresEverySetting_OnADisposableRunner()
    {
        // This test CHANGES the computer's security settings, then undoes them. It runs only on
        // GitHub-hosted runners, which are thrown away after each job, never on a person's PC.
        var onGitHubHostedRunner =
            Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true" &&
            Environment.GetEnvironmentVariable("RUNNER_ENVIRONMENT") == "github-hosted";
        if (!onGitHubHostedRunner || !OperatingSystem.IsWindows())
        {
            Assert.Inconclusive("Runs only on a GitHub-hosted Windows runner, because it changes system settings.");
        }

        using var work = new TempFolder();
        var result = RunWindowsPowerShellFile(
            Path.Combine(RepoRoot(), "tests", "SecretBank.Tests", "Scripts", "Test-BaselineApplyUndo.ps1"),
            "-RepoRoot", RepoRoot(), "-WorkDirectory", work.FullPath);
        Assert.IsNotNull(result);
        TestContext.WriteLine(result.Value.Output);
        Assert.AreEqual(0, result.Value.ExitCode, result.Value.Output);
        StringAssert.Contains(result.Value.Output, "Baseline apply/undo checks passed.");
    }
}
