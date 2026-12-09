using System.Text.Json;

namespace SecretTrace;

internal sealed record Session(string Device, DateTimeOffset Start, DateTimeOffset End, int[] Symbols)
{
    public static Session Read(string path)
    {
        var file = new FileInfo(path);
        if (file.Length > 50 * 1024 * 1024) throw new InvalidDataException("Trace exceeds 50 MiB.");
        using var reader = File.OpenText(path);
        string? first = reader.ReadLine();
        if (first is null) throw new InvalidDataException("Empty trace.");
        using var header = JsonDocument.Parse(first);
        var h = header.RootElement;
        if (h.GetProperty("type").GetString() != "session" || h.GetProperty("version").GetInt32() != 1)
            throw new InvalidDataException("Unsupported trace header.");
        string device = h.GetProperty("device").GetString() ?? throw new InvalidDataException("Missing interface.");
        DateTimeOffset start = h.GetProperty("startedUtc").GetDateTimeOffset();
        int duration = h.GetProperty("seconds").GetInt32();
        if (duration is < 1 or > 3600) throw new InvalidDataException("Invalid capture duration.");
        var synCounts = new int[61];
        var ports = Enumerable.Range(0, 61).Select(_ => new HashSet<int>()).ToArray();
        DateTimeOffset previous = start;
        long packets = 0;
        while (reader.ReadLine() is { } line)
        {
            using var document = JsonDocument.Parse(line);
            var row = document.RootElement;
            string? type = row.GetProperty("type").GetString();
            if (type == "end")
            {
                var end = row.GetProperty("endedUtc").GetDateTimeOffset();
                if (end < previous || end < start || end - start > TimeSpan.FromSeconds(duration + 10))
                    throw new InvalidDataException("Invalid session timing.");
                if (row.GetProperty("reason").GetString() == "size_limit")
                    throw new InvalidDataException("Size-limited capture is incomplete.");
                if (row.GetProperty("packetsSaved").GetInt64() != packets ||
                    row.GetProperty("packetsObserved").GetInt64() != packets)
                    throw new InvalidDataException("Packet count mismatch.");
                var stats = row.GetProperty("stats");
                if (stats.GetProperty("Dropped").GetUInt32() != 0 ||
                    stats.GetProperty("InterfaceDropped").GetUInt32() != 0)
                    throw new InvalidDataException("Capture reports dropped packets; do not train or score it.");
                if (reader.ReadLine() is not null) throw new InvalidDataException("Data follows the end record.");
                int minutes = (int)(end - start).TotalMinutes;
                var symbols = new int[minutes];
                for (int i = 0; i < minutes; i++)
                    symbols[i] = Bucket(synCounts[i]) * 4 + Bucket(ports[i].Count);
                return new Session(device, start, end, symbols);
            }
            if (type != "packet") throw new InvalidDataException("Unexpected trace record.");
            DateTimeOffset time = row.GetProperty("observedUtc").GetDateTimeOffset();
            if (time < previous || time - start > TimeSpan.FromSeconds(duration + 10))
                throw new InvalidDataException("Packet timestamps are out of order or outside the capture.");
            previous = time;
            packets++;
            var packet = row.GetProperty("packet");
            if (packet.GetProperty("Protocol").ValueKind == JsonValueKind.String &&
                packet.GetProperty("Protocol").GetString() == "TCP" &&
                packet.GetProperty("TcpFlags").ValueKind == JsonValueKind.Number &&
                (packet.GetProperty("TcpFlags").GetInt32() & 0x12) == 0x02 &&
                packet.GetProperty("DestinationPort").ValueKind == JsonValueKind.Number)
            {
                int index = (int)(time - start).TotalMinutes;
                if (index >= synCounts.Length) throw new InvalidDataException("Packet outside maximum capture duration.");
                synCounts[index]++;
                ports[index].Add(packet.GetProperty("DestinationPort").GetInt32());
            }
        }
        throw new InvalidDataException("Missing end record; capture may have failed or been interrupted.");
    }

    private static int Bucket(int n) => n switch { 0 => 0, 1 => 1, <= 4 => 2, _ => 3 };
}
