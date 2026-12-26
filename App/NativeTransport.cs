using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;
using System.IO.Pipes;
using System.ComponentModel;

sealed class NativeTransport
{
    // JvsSerial x64: HANDLE, DCB, COMMTIMEOUTS, mask, rxHint, txHint, padding.
    [StructLayout(LayoutKind.Sequential, Size = 72)]
    struct Context { public IntPtr Handle; }
    [StructLayout(LayoutKind.Sequential)]
    record struct Limits(uint Interval, uint ReadFactor, uint ReadMs, uint WriteFactor, uint WriteMs);
    const string Lib = "BattlePodIO.dll";
    [DllImport(Lib, SetLastError=true)] static extern bool InitJvsSerial(SafePipeHandle handle, out Context state, int size);
    [DllImport(Lib, SetLastError=true)] static extern bool SetJvsTimeouts(ref Context state, in Limits limits);
    [DllImport(Lib, SetLastError=true)] static extern bool ReadJvsTimed(in Context state, [Out] byte[] data, int length, out int count);
    [DllImport(Lib, SetLastError=true)] static extern bool WriteJvsTimed(in Context state, byte[] data, int length, out int count);

    readonly byte[] buffer = new byte[512];
    readonly TextWriter log;
    Context state;
    int cursor, length;
    long rx, tx;

    public static void VerifyLibrary()
    {
        var path = Path.Combine(AppContext.BaseDirectory, Lib);
        var dll = NativeLibrary.Load(path);
        foreach (var name in new[]{"InitJvsSerial","SetJvsTimeouts","ReadJvsTimed","WriteJvsTimed"})
            NativeLibrary.GetExport(dll, name);
        NativeLibrary.SetDllImportResolver(typeof(NativeTransport).Assembly,
            (name, _, _) => name == Lib ? dll : IntPtr.Zero);
    }

    // Serve owns the pipe throughout the synchronous request loop.
    public NativeTransport(NamedPipeServerStream pipe, TextWriter log)
    {
        this.log = log;
        if (!InitJvsSerial(pipe.SafePipeHandle, out state, Marshal.SizeOf<Context>()) ||
            !SetJvsTimeouts(ref state, new Limits(0,0,5000,0,5000)))
            throw new IOException("Native init", new Win32Exception(Marshal.GetLastWin32Error()));
        log.WriteLine($"BattlePodIO.dll READY pid={Environment.ProcessId}");
    }
    public int ReadByte()
    {
        if (cursor < length) return buffer[cursor++];
        while (!ReadJvsTimed(state, buffer, buffer.Length, out length))
        {
            int error = Marshal.GetLastWin32Error();
            if (error == 1460) continue;
            if (error is 109 or 232 or 233) return -1;
            throw new IOException($"Native read {error}");
        }
        if (length == 0) return -1;
        rx += length;
        cursor = 1;
        return buffer[0];
    }
    public void Write(byte[] data)
    {
        if (!WriteJvsTimed(state, data, data.Length, out int sent))
            throw new IOException($"Native write {Marshal.GetLastWin32Error()}");
        if (sent != data.Length) throw new IOException($"Short write {sent}/{data.Length}");
        tx += sent;
        if (tx == sent) log.WriteLine($"BattlePodIO.dll FIRST RX={rx} TX={tx}");
    }
}
