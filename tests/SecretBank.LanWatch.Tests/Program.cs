using SecretBank.LanWatch;
using System.Text.Json;

static void Contains(string expected, byte[] input)
{
    string actual = PacketSummary.Describe(input);
    if (!actual.Contains(expected, StringComparison.Ordinal))
        throw new Exception($"Expected '{expected}' in '{actual}'");
}

static byte[] Hex(string value) => Convert.FromHexString(value.Replace(" ", ""));

Contains("truncated Ethernet", []);
Contains("truncated VLAN", Hex("001122334455 66778899aabb 8100 0001"));
Contains("ARP op=1 192.168.20.10 -> 192.168.20.1",
    Hex("ffffffffffff 001122334455 0806 0001080006040001 001122334455 c0a8140a 000000000000 c0a81401"));
Contains("IPv4 192.168.20.10 -> 8.8.8.8 UDP ports 12345 -> 53",
    Hex("001122334455 66778899aabb 8100 0001 0800 4500001c0000000040110000 c0a8140a 08080808 30390035 00080000"));
Contains("non-initial fragment",
    Hex("001122334455 66778899aabb 0800 450000180000000140110000 c0a8140a 08080808 30390035"));
Contains("UDP (ports unavailable)",
    Hex("001122334455 66778899aabb 0800 450000140000000040110000 c0a8140a 08080808 30390035"));
Contains("IPv6 ::1 -> ::2 TCP ports 443 -> 12345",
    Hex("001122334455 66778899aabb 86dd 6000000000040640 00000000000000000000000000000001 00000000000000000000000000000002 01bb3039"));
Contains("protocol=44 (extension headers not decoded)",
    Hex("001122334455 66778899aabb 86dd 6000000000042c40 00000000000000000000000000000001 00000000000000000000000000000002 01bb3039"));
var syn = PacketSummary.Parse(Hex("001122334455 66778899aabb 0800 450000280000000040060000 c0a8140a 08080808 30390035 0000000000000000 5002 000000000000"));
if (syn.Protocol != "TCP" || syn.SourcePort != 12345 || syn.DestinationPort != 53 || syn.TcpFlags != 2)
    throw new Exception("TCP SYN metadata not parsed correctly.");
var later = PacketSummary.Parse(Hex("001122334455 66778899aabb 0800 450000280000000140060000 c0a8140a 08080808 30390035 0000000000000000 5002 000000000000"));
if (later.SourcePort is not null || later.TcpFlags is not null) throw new Exception("Fragment exposed false ports or flags.");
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
string temp = Path.Combine(Path.GetTempPath(), $"secretbank-tests-{Guid.NewGuid():N}");
Directory.CreateDirectory(temp);
try
{
    var now = new DateTimeOffset(2026, 12, 9, 0, 0, 0, TimeSpan.Zero);
    string oldPath;
    using (var old = TraceFile.Create(temp, now.AddDays(-8)))
    {
        oldPath = old.Path;
        if (!old.Write(new { type = "packet", packet = syn })) throw new Exception("Trace write failed.");
    }
    File.SetLastWriteTimeUtc(oldPath, now.AddDays(-8).UtcDateTime);
    string recentPath;
    using (var recent = TraceFile.Create(temp, now.AddDays(-1)))
    {
        recentPath = recent.Path;
        recent.Write(new { type = "packet", packet = syn });
    }
    string unrelated = Path.Combine(temp, "secrettrace-not-a-session.jsonl");
    File.WriteAllText(unrelated, "keep");
    using (var document = JsonDocument.Parse(File.ReadAllText(recentPath)))
        if (document.RootElement.GetProperty("packet").GetProperty("TcpFlags").GetInt32() != 2)
            throw new Exception("Structured metadata missing.");
    TraceFile.Purge(temp, now);
    if (File.Exists(oldPath) || !File.Exists(recentPath) || !File.Exists(unrelated))
        throw new Exception("Retention cleanup affected the wrong files.");

    string trainingPath = Path.Combine(temp, "training.jsonl");
    string testPath = Path.Combine(temp, "test.jsonl");
    CreateStudyTrace(trainingPath, now, 12, 0);
    CreateStudyTrace(testPath, now.AddMinutes(13), 2, 0);
    var session = SecretTrace.Session.Read(trainingPath);
    if (session.Symbols.Length != 12 || session.Symbols[0] != 5 || session.Symbols[1] != 0)
        throw new Exception("Minute feature extraction failed.");
    if (SecretTrace.Program.Main(["study", trainingPath, testPath]) != 0)
        throw new Exception("Study failed on valid chronological sessions.");
    if (SecretTrace.Program.Main(["study", testPath, trainingPath]) == 0)
        throw new Exception("Study accepted overlapping/reversed data.");
    string burstPath = Path.Combine(temp, "burst.jsonl");
    CreateStudyTrace(burstPath, now.AddMinutes(16), 1, 0, burst: true);
    var burst = SecretTrace.Session.Read(burstPath);
    if (burst.Symbols[0] != 15) throw new Exception("SYN burst feature extraction failed.");
    var model = SecretTrace.Program.Smooth(SecretModel.Core.Hmm.HiddenMarkovModel
        .CreateRandom(73, stateCount: 2, symbolCount: 16).Train([session.Symbols]).Model);
    double normalScore = -model.StepLogLikelihoods([5])[0];
    double burstScore = -model.StepLogLikelihoods(burst.Symbols)[0];
    if (!double.IsFinite(burstScore) || burstScore <= normalScore)
        throw new Exception("Synthetic unseen burst should be less likely than the training symbol.");
    string droppedPath = Path.Combine(temp, "dropped.jsonl");
    CreateStudyTrace(droppedPath, now, 12, 1);
    try { SecretTrace.Session.Read(droppedPath); throw new Exception("Dropped capture accepted."); }
    catch (InvalidDataException ex) when (ex.Message.Contains("dropped", StringComparison.Ordinal)) { }
    string incomplete = Path.Combine(temp, "incomplete.jsonl");
    File.WriteAllLines(incomplete, File.ReadAllLines(trainingPath).SkipLast(1));
    try { SecretTrace.Session.Read(incomplete); throw new Exception("Incomplete capture accepted."); }
    catch (InvalidDataException ex) when (ex.Message.Contains("end record", StringComparison.Ordinal)) { }
}
finally
{
    foreach (string file in Directory.GetFiles(temp)) File.Delete(file);
    Directory.Delete(temp);
}
Console.WriteLine("Packet summary tests passed.");

static void CreateStudyTrace(string path, DateTimeOffset start, int minutes, uint dropped, bool burst = false)
{
    using var writer = new StreamWriter(path);
    void Write(object value) => writer.WriteLine(JsonSerializer.Serialize(value));
    Write(new { type = "session", version = 1, startedUtc = start, device = "test", seconds = minutes * 60 });
    int count = 0;
    for (int i = 0; i < minutes; i += 2)
    {
        for (int j = 0; j < (burst ? 5 : 1); j++)
        {
            Write(new { type = "packet", observedUtc = start.AddMinutes(i).AddSeconds(j + 1),
                packet = new { Protocol = "TCP", TcpFlags = 2, DestinationPort = 443 + j } });
            count++;
        }
    }
    Write(new { type = "end", endedUtc = start.AddMinutes(minutes), packetsSaved = count,
        packetsObserved = count, reason = "timeout", stats = new { Received = count, Dropped = dropped, InterfaceDropped = 0 } });
}
