using SecretBank.LanWatch;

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
Console.WriteLine("Packet summary tests passed.");
