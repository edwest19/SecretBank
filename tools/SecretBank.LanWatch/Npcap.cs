using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;

namespace SecretBank.LanWatch;

[SupportedOSPlatform("windows")]
internal static class Npcap
{
    private const int ErrorBufferSize = 256;
    private const int EthernetLinkType = 1;
    private static IntPtr library;

    public static void Load()
    {
        string path = Path.Combine(Environment.SystemDirectory, "Npcap", "wpcap.dll");
        library = LoadLibraryEx(path, IntPtr.Zero, 0x00000100 | 0x00001000);
        if (library == IntPtr.Zero)
            throw new Win32Exception(Marshal.GetLastWin32Error(),
                $"Could not load Npcap from {path}. Install Npcap from its official source.");
        NativeLibrary.SetDllImportResolver(typeof(Npcap).Assembly,
            (name, _, _) => name == "wpcap.dll" ? library : IntPtr.Zero);
    }

    public static List<Device> GetDevices()
    {
        var error = new StringBuilder(ErrorBufferSize);
        if (pcap_findalldevs(out IntPtr head, error) != 0)
            throw new InvalidOperationException($"Could not enumerate interfaces: {error}");
        try
        {
            var result = new List<Device>();
            for (IntPtr current = head; current != IntPtr.Zero;)
            {
                var item = Marshal.PtrToStructure<PcapInterface>(current);
                string? name = Marshal.PtrToStringAnsi(item.Name);
                if (name is not null)
                    result.Add(new Device(name, Marshal.PtrToStringAnsi(item.Description) ?? "(no description)"));
                current = item.Next;
            }
            return result;
        }
        finally { pcap_freealldevs(head); }
    }

    public static Capture Open(string device)
    {
        var error = new StringBuilder(ErrorBufferSize);
        IntPtr handle = pcap_open_live(device, 96, 0, 1000, error);
        if (handle == IntPtr.Zero)
            throw new InvalidOperationException($"Could not open interface: {error}");
        try
        {
            if (pcap_datalink(handle) != EthernetLinkType)
                throw new InvalidOperationException("Only Ethernet-format capture interfaces are supported.");
            if (pcap_setnonblock(handle, 1, error) != 0)
                throw new InvalidOperationException($"Could not enable nonblocking capture: {error}");
            return new Capture(handle);
        }
        catch
        {
            pcap_close(handle);
            throw;
        }
    }

    internal sealed record Device(string Name, string Description);

    internal sealed class Capture(IntPtr handle) : IDisposable
    {
        public byte[]? Next()
        {
            int result = pcap_next_ex(handle, out IntPtr header, out IntPtr data);
            if (result == 0) return null;
            if (result != 1)
                throw new InvalidOperationException($"Capture stopped: {Marshal.PtrToStringAnsi(pcap_geterr(handle))}");
            // Windows timeval uses two 32-bit longs, even in a 64-bit process.
            uint length = unchecked((uint)Marshal.ReadInt32(header, 8));
            if (length > 96) throw new InvalidOperationException("Npcap returned an invalid capture length.");
            var bytes = new byte[(int)length];
            Marshal.Copy(data, bytes, 0, bytes.Length);
            return bytes;
        }
        public CaptureStats Stats()
        {
            if (pcap_stats(handle, out var stats) != 0)
                throw new InvalidOperationException($"Could not read capture statistics: {Marshal.PtrToStringAnsi(pcap_geterr(handle))}");
            return new CaptureStats(stats.Received, stats.Dropped, stats.InterfaceDropped);
        }
        public void Dispose() => pcap_close(handle);
    }

    internal sealed record CaptureStats(uint Received, uint Dropped, uint InterfaceDropped);

    [StructLayout(LayoutKind.Sequential)]
    private struct PcapStats
    {
        public uint Received;
        public uint Dropped;
        public uint InterfaceDropped;
        public uint Captured;
        public uint NetDropped;
        public uint Sent;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PcapInterface
    {
        public IntPtr Next;
        public IntPtr Name;
        public IntPtr Description;
        public IntPtr Addresses;
        public uint Flags;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr LoadLibraryEx(string path, IntPtr file, uint flags);
    [DllImport("wpcap.dll", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    private static extern int pcap_findalldevs(out IntPtr devices, StringBuilder error);
    [DllImport("wpcap.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern void pcap_freealldevs(IntPtr devices);
    [DllImport("wpcap.dll", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    private static extern IntPtr pcap_open_live(string device, int snaplen, int promiscuous, int timeout, StringBuilder error);
    [DllImport("wpcap.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int pcap_datalink(IntPtr handle);
    [DllImport("wpcap.dll", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    private static extern int pcap_setnonblock(IntPtr handle, int nonblock, StringBuilder error);
    [DllImport("wpcap.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int pcap_next_ex(IntPtr handle, out IntPtr header, out IntPtr data);
    [DllImport("wpcap.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr pcap_geterr(IntPtr handle);
    [DllImport("wpcap.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int pcap_stats(IntPtr handle, out PcapStats stats);
    [DllImport("wpcap.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern void pcap_close(IntPtr handle);
}
