using System.Buffers.Binary;
using System.Net;

namespace SecretBank.LanWatch;

internal static class PacketSummary
{
    public static string Describe(ReadOnlySpan<byte> packet)
    {
        if (packet.Length < 14) return "truncated Ethernet frame";
        string prefix = $"Ethernet {Mac(packet[6..12])} -> {Mac(packet[..6])}";
        int offset = 14;
        ushort type = U16(packet[12..]);
        int tags = 0;
        while (type is 0x8100 or 0x88a8)
        {
            if (packet.Length < offset + 4) return $"{prefix} truncated VLAN";
            if (++tags > 2) return $"{prefix} unsupported VLAN nesting";
            type = U16(packet[(offset + 2)..]);
            offset += 4;
        }
        var data = packet[offset..];
        if (type == 0x0806)
        {
            if (data.Length < 28) return $"{prefix} truncated ARP";
            if (U16(data) != 1 || U16(data[2..]) != 0x0800 || data[4] != 6 || data[5] != 4)
                return $"{prefix} ARP (unsupported address format)";
            return $"{prefix} ARP op={U16(data[6..])} {new IPAddress(data[14..18])} -> {new IPAddress(data[24..28])}";
        }
        if (type == 0x0800)
        {
            if (data.Length < 20 || data[0] >> 4 != 4) return $"{prefix} truncated or invalid IPv4";
            int headerLength = (data[0] & 15) * 4;
            int totalLength = U16(data[2..]);
            if (headerLength < 20 || totalLength < headerLength || data.Length < headerLength)
                return $"{prefix} truncated or invalid IPv4";
            string source = new IPAddress(data[12..16]).ToString();
            string destination = new IPAddress(data[16..20]).ToString();
            bool nonInitialFragment = (U16(data[6..]) & 0x1fff) != 0;
            var transport = data[headerLength..Math.Min(data.Length, totalLength)];
            return $"{prefix} IPv4 {source} -> {destination} {Transport(data[9], transport, nonInitialFragment)}";
        }
        if (type == 0x86dd)
        {
            if (data.Length < 40 || data[0] >> 4 != 6) return $"{prefix} truncated or invalid IPv6";
            string source = new IPAddress(data[8..24]).ToString();
            string destination = new IPAddress(data[24..40]).ToString();
            int payloadLength = U16(data[4..]);
            var transport = data[40..Math.Min(data.Length, 40 + payloadLength)];
            return $"{prefix} IPv6 {source} -> {destination} {Transport(data[6], transport, false)}";
        }
        return $"{prefix} EtherType=0x{type:X4}";
    }

    private static string Transport(byte protocol, ReadOnlySpan<byte> data, bool fragment)
    {
        if (fragment) return $"protocol={protocol} (non-initial fragment; ports unavailable)";
        if (protocol is 6 or 17)
        {
            string name = protocol == 6 ? "TCP" : "UDP";
            return data.Length < 4
                ? $"{name} (ports unavailable)"
                : $"{name} ports {U16(data)} -> {U16(data[2..])}";
        }
        return protocol switch
        {
            1 => "ICMP",
            58 => "ICMPv6",
            _ => $"protocol={protocol} (extension headers not decoded)"
        };
    }

    private static ushort U16(ReadOnlySpan<byte> data) => BinaryPrimitives.ReadUInt16BigEndian(data);
    private static string Mac(ReadOnlySpan<byte> data) => Convert.ToHexString(data);
}
