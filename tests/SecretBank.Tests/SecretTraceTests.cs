// ============================================================================
// Copyright (c) 2026 Edwin West. Licensed under the MIT License (see LICENSE).
// AI-GENERATED CODE: This file was written by Claude (Anthropic). It moves the
// SecretTrace checks from the old console program tests/SecretBank.LanWatch.Tests/Program.cs
// into MSTest, with the same inputs and expected values.
// SecretBank is a project built with AI-generated code; see README.md.
// ============================================================================
using SecretModel.Core.Hmm;
using static SecretBank.Tests.TestHelper;

namespace SecretBank.Tests;

/// <summary>SecretTrace's session reader, feature extraction and study command, on synthetic captures.</summary>
[TestClass]
public sealed class SecretTraceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 0, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public void SessionRead_ExtractsPerMinuteSymbols()
    {
        using var temp = new TempFolder();
        string training = temp.PathOf("training.jsonl");
        CreateStudyTrace(training, Now, 12, 0);

        var session = SecretTrace.Session.Read(training);
        Assert.HasCount(12, session.Symbols);
        Assert.AreEqual(5, session.Symbols[0]);
        Assert.AreEqual(0, session.Symbols[1]);
    }

    [TestMethod]
    public void Study_AcceptsChronologicalSessions_AndRejectsReversedOnes()
    {
        using var temp = new TempFolder();
        string training = temp.PathOf("training.jsonl");
        string test = temp.PathOf("test.jsonl");
        CreateStudyTrace(training, Now, 12, 0);
        CreateStudyTrace(test, Now.AddMinutes(13), 2, 0);

        Assert.AreEqual(0, SecretTrace.Program.Main(["study", training, test]), "Study failed on valid chronological sessions.");
        Assert.AreNotEqual(0, SecretTrace.Program.Main(["study", test, training]), "Study accepted overlapping/reversed data.");
    }

    [TestMethod]
    public void SynBurst_IsTopSymbol_AndLessLikelyThanTraining()
    {
        using var temp = new TempFolder();
        string training = temp.PathOf("training.jsonl");
        string burstPath = temp.PathOf("burst.jsonl");
        CreateStudyTrace(training, Now, 12, 0);
        CreateStudyTrace(burstPath, Now.AddMinutes(16), 1, 0, burst: true);

        var session = SecretTrace.Session.Read(training);
        var burst = SecretTrace.Session.Read(burstPath);
        Assert.AreEqual(15, burst.Symbols[0], "SYN burst feature extraction failed.");

        var model = SecretTrace.Program.Smooth(HiddenMarkovModel
            .CreateRandom(73, stateCount: 2, symbolCount: 16).Train([session.Symbols]).Model);
        double normalScore = -model.StepLogLikelihoods([5])[0];
        double burstScore = -model.StepLogLikelihoods(burst.Symbols)[0];
        Assert.IsTrue(double.IsFinite(burstScore), "Burst score is not finite.");
        Assert.IsGreaterThan(normalScore, burstScore, "Synthetic unseen burst should be less likely than the training symbol.");
    }

    [TestMethod]
    public void SessionRead_RejectsCaptureWithDroppedPackets()
    {
        using var temp = new TempFolder();
        string dropped = temp.PathOf("dropped.jsonl");
        CreateStudyTrace(dropped, Now, 12, 1);

        var ex = Assert.Throws<InvalidDataException>(() => SecretTrace.Session.Read(dropped));
        Assert.Contains("dropped", ex.Message);
    }

    [TestMethod]
    public void SessionRead_RejectsCaptureWithoutEndRecord()
    {
        using var temp = new TempFolder();
        string training = temp.PathOf("training.jsonl");
        string incomplete = temp.PathOf("incomplete.jsonl");
        CreateStudyTrace(training, Now, 12, 0);
        File.WriteAllLines(incomplete, File.ReadAllLines(training).SkipLast(1));

        var ex = Assert.Throws<InvalidDataException>(() => SecretTrace.Session.Read(incomplete));
        Assert.Contains("end record", ex.Message);
    }
}
