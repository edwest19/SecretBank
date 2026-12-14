// ============================================================================
// Copyright (c) 2026 Edwin West. Licensed under the MIT License (see LICENSE).
// AI-GENERATED CODE: This file was written by Claude (Anthropic). It moves the
// SecretBank.LanWatch checks from the old console program tests/SecretBank.LanWatch.Tests/Program.cs
// into MSTest, one check per test, with the same inputs and expected values.
// SecretBank is a project built with AI-generated code; see README.md.
// ============================================================================
using System.Text.Json;
using SecretBank.LanWatch;
using static SecretBank.Tests.TestHelper;

namespace SecretBank.Tests;

/// <summary>Packet parsing and capture-file retention in SecretBank.LanWatch. Synthetic frames only; Npcap is not tested.</summary>
[TestClass]
public sealed class LanWatchTests
{
    private const string Syn = "001122334455 66778899aabb 0800 450000280000000040060000 c0a8140a 08080808 30390035 0000000000000000 5002 000000000000";

    private static void AssertDescribes(string expected, byte[] input)
    {
        string actual = PacketSummary.Describe(input);
        Assert.Contains(expected, actual, $"Expected '{expected}' in '{actual}'");
    }

    [TestMethod]
    public void Describe_EmptyFrame_IsTruncatedEthernet() =>
        AssertDescribes("truncated Ethernet", []);

    [TestMethod]
    public void Describe_ShortVlanFrame_IsTruncatedVlan() =>
        AssertDescribes("truncated VLAN", Hex("001122334455 66778899aabb 8100 0001"));

    [TestMethod]
    public void Describe_ArpRequest() =>
        AssertDescribes("ARP op=1 192.168.20.10 -> 192.168.20.1",
            Hex("ffffffffffff 001122334455 0806 0001080006040001 001122334455 c0a8140a 000000000000 c0a81401"));

    [TestMethod]
    public void Describe_VlanTaggedIpv4Udp() =>
        AssertDescribes("IPv4 192.168.20.10 -> 8.8.8.8 UDP ports 12345 -> 53",
            Hex("001122334455 66778899aabb 8100 0001 0800 4500001c0000000040110000 c0a8140a 08080808 30390035 00080000"));

    [TestMethod]
    public void Describe_NonInitialFragment() =>
        AssertDescribes("non-initial fragment",
            Hex("001122334455 66778899aabb 0800 450000180000000140110000 c0a8140a 08080808 30390035"));

    [TestMethod]
    public void Describe_TruncatedUdpHeader_HasNoPorts() =>
        AssertDescribes("UDP (ports unavailable)",
            Hex("001122334455 66778899aabb 0800 450000140000000040110000 c0a8140a 08080808 30390035"));

    [TestMethod]
    public void Describe_Ipv6Tcp() =>
        AssertDescribes("IPv6 ::1 -> ::2 TCP ports 443 -> 12345",
            Hex("001122334455 66778899aabb 86dd 6000000000040640 00000000000000000000000000000001 00000000000000000000000000000002 01bb3039"));

    [TestMethod]
    public void Describe_Ipv6ExtensionHeader_NotDecoded() =>
        AssertDescribes("protocol=44 (extension headers not decoded)",
            Hex("001122334455 66778899aabb 86dd 6000000000042c40 00000000000000000000000000000001 00000000000000000000000000000002 01bb3039"));

    [TestMethod]
    public void Parse_TcpSyn_ReturnsPortsAndFlags()
    {
        var syn = PacketSummary.Parse(Hex(Syn));
        Assert.AreEqual("TCP", syn.Protocol);
        Assert.AreEqual(12345, (int?)syn.SourcePort);
        Assert.AreEqual(53, (int?)syn.DestinationPort);
        Assert.AreEqual(2, (int?)syn.TcpFlags);
    }

    [TestMethod]
    public void Parse_NonInitialTcpFragment_HasNoPortsOrFlags()
    {
        var later = PacketSummary.Parse(Hex("001122334455 66778899aabb 0800 450000280000000140060000 c0a8140a 08080808 30390035 0000000000000000 5002 000000000000"));
        Assert.IsNull(later.SourcePort, "Fragment exposed false ports.");
        Assert.IsNull(later.TcpFlags, "Fragment exposed false flags.");
    }

    [TestMethod]
    public void Describe_RandomFramesOfEveryLength_DoNotThrow()
    {
        var random = new Random(11);
        foreach (ushort type in new ushort[] { 0x0800, 0x0806, 0x86dd, 0x8100 })
        {
            for (int length = 14; length <= 96; length++)
            {
                var frame = new byte[length];
                random.NextBytes(frame);
                frame[12] = (byte)(type >> 8);
                frame[13] = (byte)type;
                PacketSummary.Describe(frame);
            }
        }
    }

    [TestMethod]
    public void TraceFile_WritesStructuredMetadata_AndPurgeDeletesOnlyExpiredSessions()
    {
        using var temp = new TempFolder();
        var syn = PacketSummary.Parse(Hex(Syn));
        var now = new DateTimeOffset(2026, 12, 9, 0, 0, 0, TimeSpan.Zero);

        string oldPath;
        using (var old = TraceFile.Create(temp.FullPath, now.AddDays(-8)))
        {
            oldPath = old.Path;
            Assert.IsTrue(old.Write(new { type = "packet", packet = syn }), "Trace write failed.");
        }

        File.SetLastWriteTimeUtc(oldPath, now.AddDays(-8).UtcDateTime);
        string recentPath;
        using (var recent = TraceFile.Create(temp.FullPath, now.AddDays(-1)))
        {
            recentPath = recent.Path;
            recent.Write(new { type = "packet", packet = syn });
        }

        string unrelated = temp.PathOf("secrettrace-not-a-session.jsonl");
        File.WriteAllText(unrelated, "keep");

        using (var document = JsonDocument.Parse(File.ReadAllText(recentPath)))
        {
            Assert.AreEqual(2, document.RootElement.GetProperty("packet").GetProperty("TcpFlags").GetInt32(), "Structured metadata missing.");
        }

        TraceFile.Purge(temp.FullPath, now);
        Assert.IsFalse(File.Exists(oldPath), "Expired session file was not deleted.");
        Assert.IsTrue(File.Exists(recentPath), "Recent session file was deleted.");
        Assert.IsTrue(File.Exists(unrelated), "Unrelated file was deleted.");
    }
}
