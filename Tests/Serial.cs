using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

[StructLayout(LayoutKind.Sequential)]
struct Serial
{
    [StructLayout(LayoutKind.Sequential, Size = 28)]
    struct Dcb
    {
        public uint Length, Baud, Flags;
        public ushort Reserved, XonLimit, XoffLimit;
        public byte Bits, Parity, Stop;
    }
    [StructLayout(LayoutKind.Sequential)]
    record struct Timeouts(uint Interval, uint ReadFactor, uint Read, uint WriteFactor, uint Write);
    [StructLayout(LayoutKind.Sequential)]
    record struct Status(uint Flags, uint Input, uint Output);

    private IntPtr handle;
    private Dcb line;
    private Timeouts timeouts;
    private uint mask, rx, tx;
    const string Lib = "BattlePodIO.dll";
    [DllImport(Lib)] static extern bool InitJvsSerial(SafeFileHandle port, out Serial s, int size);
    [DllImport(Lib, SetLastError=true)] static extern bool SetJvsState(ref Serial s, in Dcb line);
    [DllImport(Lib)] static extern bool GetJvsState(in Serial s, out Dcb line);
    [DllImport(Lib)] static extern bool SetJvsTimeouts(ref Serial s, in Timeouts t);
    [DllImport(Lib)] static extern bool GetJvsTimeouts(in Serial s, out Timeouts t);
    [DllImport(Lib, SetLastError=true)] static extern bool ReadJvsTimed(in Serial s, [Out] byte[] data, int size, out uint count);
    [DllImport(Lib)] static extern bool SetJvsMask(ref Serial s, uint mask);
    [DllImport(Lib)] static extern bool GetJvsMask(in Serial s, out uint mask);
    [DllImport(Lib)] static extern bool SetupJvsQueues(ref Serial s, uint rx, uint tx);
    [DllImport(Lib)] static extern bool GetJvsCommStatus(in Serial s, out uint errors, out Status status);

    public static Serial Verify(SafeFileHandle port)
    {
        if (!InitJvsSerial(port, out var s, Marshal.SizeOf<Serial>()) ||
            !GetJvsState(s, out var d) || d.Length != 28 || d.Baud != 115200 ||
            d.Bits != 8 || d.Parity != 0 || d.Stop != 0)
            throw new IOException("Serial defaults");
        var fresh = s;
        d.Baud = 9600;
        if (!SetJvsState(ref s, d)) throw new IOException("Serial set");
        d.Bits = 9;
        if (SetJvsState(ref s, d) || Marshal.GetLastWin32Error() != 87 ||
            !GetJvsState(s, out var saved) || saved.Bits != 8 || saved.Baud != 9600 ||
            fresh.line.Baud != 115200) throw new IOException("Serial validation");
        var t = new Timeouts(1, 2, 3, 4, 5);
        if (!SetJvsTimeouts(ref s, t) || !GetJvsTimeouts(s, out var read) || read != t ||
            !SetJvsMask(ref s, 0x19) || !GetJvsMask(s, out var m) || m != 0x19 ||
            !SetupJvsQueues(ref s, 1024, 2048) || s.rx != 1024 || s.tx != 2048)
            throw new IOException("Serial configuration");
        Console.WriteLine("Serial OK");
        return fresh;
    }

    public void CheckPending(uint count)
    {
        if (!GetJvsCommStatus(this, out var errors, out var status) || errors != 0 ||
            status != new Status(0, count, 0)) throw new IOException("COMSTAT");
    }

    public void CheckTimeout(FileStream client)
    {
        byte[] data = new byte[7];
        if (!SetJvsTimeouts(ref this, new Timeouts(0,0,25,0,0))) throw new IOException("Deadline");
        var timer = System.Diagnostics.Stopwatch.StartNew();
        if (ReadJvsTimed(this, data, data.Length, out var count) ||
            Marshal.GetLastWin32Error() != 1460 || count != 0 || timer.ElapsedMilliseconds < 15)
            throw new IOException("Timeout");
        if (!SetJvsTimeouts(ref this, new Timeouts(0,0,1000,0,0))) throw new IOException("Deadline");
        client.Write(Convert.FromHexString("E001021114"));
        if (!ReadJvsTimed(this, data, data.Length, out count) || count != 7 ||
            Convert.ToHexString(data) != "E0000401013137") throw new IOException("Recovery");
        Console.WriteLine("Timeout + recovery OK");
    }
}
