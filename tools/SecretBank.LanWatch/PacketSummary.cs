using System.Buffers.Binary;
using System.Net;

namespace SecretBank.LanWatch;

internal sealed record PacketMetadata(
    string SourceMac, string DestinationMac, string Network,
    string? SourceIp = null, string? DestinationIp = null,
    string? Protocol = null, int? SourcePort = null, int? DestinationPort = null,
    int? ArpOperation = null, int? TcpFlags = null, string? Note = null);

internal static class PacketSummary
{
    public static string Describe(ReadOnlySpan<byte> packet)
    {
        var m = Parse(packet);
        string prefix = $"Ethernet {m.SourceMac} -> {m.DestinationMac}";
        if (m.SourceIp is null) return $"{prefix} {m.Network}{(m.Note is null ? "" : $" {m.Note}")}";
        string addresses = $"{m.SourceIp} -> {m.DestinationIp}";
        if (m.Network == "ARP") return $"{prefix} ARP op={m.ArpOperation} {addresses}";
        string ports = m.SourcePort is null ? "" : $" ports {m.SourcePort} -> {m.DestinationPort}";
        return $"{prefix} {m.Network} {addresses} {m.Protocol}{ports}{(m.Note is null ? "" : $" ({m.Note})")}";
    }

    public static PacketMetadata Parse(ReadOnlySpan<byte> packet)
    {
        if (packet.Length < 14) return new("", "", "truncated Ethernet frame");
        string sourceMac = Convert.ToHexString(packet[6..12]);
        string destinationMac = Convert.ToHexString(packet[..6]);
        int offset = 14;
        ushort type = U16(packet[12..]);
        int tags = 0;
        while (type is 0x8100 or 0x88a8)
        {
            if (packet.Length < offset + 4) return new(sourceMac, destinationMac, "truncated VLAN");
            if (++tags > 2) return new(sourceMac, destinationMac, "unsupported VLAN nesting");
            type = U16(packet[(offset + 2)..]);
            offset += 4;
        }
        var data = packet[offset..];
        if (type == 0x0806)
        {
            if (data.Length < 28) return new(sourceMac, destinationMac, "truncated ARP");
            if (U16(data) != 1 || U16(data[2..]) != 0x0800 || data[4] != 6 || data[5] != 4)
                return new(sourceMac, destinationMac, "ARP", Note: "(unsupported address format)");
            return new(sourceMac, destinationMac, "ARP",
                new IPAddress(data[14..18]).ToString(), new IPAddress(data[24..28]).ToString(),
                ArpOperation: U16(data[6..]));
        }
        if (type == 0x0800)
        {
            if (data.Length < 20 || data[0] >> 4 != 4) return new(sourceMac, destinationMac, "truncated or invalid IPv4");
            int headerLength = (data[0] & 15) * 4;
            int totalLength = U16(data[2..]);
            if (headerLength < 20 || totalLength < headerLength || data.Length < headerLength)
                return new(sourceMac, destinationMac, "truncated or invalid IPv4");
            bool nonInitialFragment = (U16(data[6..]) & 0x1fff) != 0;
            var transport = data[headerLength..Math.Min(data.Length, totalLength)];
            return Ip(sourceMac, destinationMac, "IPv4", new IPAddress(data[12..16]).ToString(),
                new IPAddress(data[16..20]).ToString(), data[9], transport, nonInitialFragment);
        }
        if (type == 0x86dd)
        {
            if (data.Length < 40 || data[0] >> 4 != 6) return new(sourceMac, destinationMac, "truncated or invalid IPv6");
            int payloadLength = U16(data[4..]);
            var transport = data[40..Math.Min(data.Length, 40 + payloadLength)];
            return Ip(sourceMac, destinationMac, "IPv6", new IPAddress(data[8..24]).ToString(),
                new IPAddress(data[24..40]).ToString(), data[6], transport, false);
        }
        return new(sourceMac, destinationMac, $"EtherType=0x{type:X4}");
    }

    private static PacketMetadata Ip(string smac, string dmac, string network, string src, string dst,
        byte protocol, ReadOnlySpan<byte> data, bool fragment)
    {
        string name = protocol switch { 6 => "TCP", 17 => "UDP", 1 => "ICMP", 58 => "ICMPv6", _ => $"protocol={protocol}" };
        if (fragment) return new(smac, dmac, network, src, dst, name, Note: "non-initial fragment; ports unavailable");
        if (protocol is 6 or 17)
        {
            if (data.Length < 4) return new(smac, dmac, network, src, dst, name, Note: "ports unavailable");
            int? flags = protocol == 6 && data.Length >= 14 ? data[13] : null;
            return new(smac, dmac, network, src, dst, name, U16(data), U16(data[2..]), TcpFlags: flags);
        }
        return new(smac, dmac, network, src, dst, name,
            Note: protocol is 1 or 58 ? null : "extension headers not decoded");
    }
    private static ushort U16(ReadOnlySpan<byte> data) => BinaryPrimitives.ReadUInt16BigEndian(data);
}
