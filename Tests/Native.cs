using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

static class Native
{
    [DllImport("BattlePodIO.dll", SetLastError = true)]
    static extern bool GetJvsPending(SafeFileHandle port, out uint bytes);

    [DllImport("BattlePodIO.dll", SetLastError = true)]
    static extern bool DiscardJvsInput(SafeFileHandle port);

    public static void CheckQueue(FileStream client)
    {
        var port = client.SafeFileHandle;
        var serial = Serial.Verify(port);
        serial.CheckPending(0);
        serial.CheckTimeout(client);
        uint Pending()
        {
            if (!GetJvsPending(port, out uint count))
                throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            return count;
        }
        if (Pending() != 0 || !DiscardJvsInput(port)) throw new IOException("Queue not empty");
        // The server may block writing its reply until the client consumes it.
        client.Write(Convert.FromHexString("E001021114"));
        if (!SpinWait.SpinUntil(() => Pending() == 7, 2000))
            throw new IOException($"Unexpected queue size {Pending()}");
        serial.CheckPending(7);
        if (!DiscardJvsInput(port) || Pending() != 0) throw new IOException("Discard failed");
        serial.CheckPending(0);
        Console.WriteLine("Queue OK: 0 -> 7 -> 0");
        using var deadline = new CancellationTokenSource(2000);
        var request = Convert.FromHexString("E001021114");
        var response = Convert.FromHexString("E0000401013137");
        var writer = Task.Run(async () =>
        {
            for (int i = 0; i < 40; i++) await client.WriteAsync(request, deadline.Token);
        });
        byte[] result = new byte[response.Length];
        for (int i = 0; i < 40; i++)
        {
            client.ReadExactlyAsync(result, deadline.Token).AsTask().GetAwaiter().GetResult();
            if (!result.SequenceEqual(response)) throw new IOException("Unexpected reply");
        }
        writer.GetAwaiter().GetResult();
        if (Pending() != 0) throw new IOException("Unread reply");
        Console.WriteLine("Duplex OK: 40");
    }

    [DllImport("BattlePodIO.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    static extern SafeFileHandle OpenJvsPort(string port, string suffix, bool asyncIO);

    [DllImport("BattlePodIO.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    static extern bool GetJvsStatus(string suffix, out uint value);

    public static FileStream Connect(string suffix)
    {
        using var invalid = OpenJvsPort("COM4", suffix, true);
        if (!invalid.IsInvalid || Marshal.GetLastWin32Error() != 87)
            throw new InvalidDataException("COM4");
        if (GetJvsStatus(Guid.NewGuid().ToString("N"), out _))
            throw new InvalidDataException("Missing server");
        Check(suffix, 0);
        var handle = OpenJvsPort("COM3", suffix, true);
        if (handle.IsInvalid) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        return new FileStream(handle, FileAccess.ReadWrite, 1, true);
    }

    public static void Check(string suffix, int addressed)
    {
        if (!GetJvsStatus(suffix, out var value) || value != (addressed == 1 ? 0x30 : 0x10))
            throw new InvalidDataException($"JVS status {value:X}");
    }
}
