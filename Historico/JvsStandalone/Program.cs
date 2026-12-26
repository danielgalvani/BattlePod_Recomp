using System.IO.MemoryMappedFiles;
using System.IO.Pipes;
using System.Text;

#if BATTLEPOD_LIVE
NativeTransport.VerifyLibrary();
#endif

#if BATTLEPOD_NATIVE_TEST
bool test = true;
var controller = new Controller(Path.Combine(AppContext.BaseDirectory, "..", "..", "Launcher", "teknoparrot.ini"));
#else
bool test = args.Contains("--test");
var controller = new Controller(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Launcher", "teknoparrot.ini"));
#endif
if (args.Contains("--probe") || args.Contains("--monitor"))
{
    do
    {
        var sample = controller.Read();
        Console.WriteLine(controller.Slot < 0 ? "Sem controle XInput" : $"XInput {controller.Slot} {sample}");
        if (!args.Contains("--monitor")) break;
        Thread.Sleep(150);
    } while (true);
    return;
}
string suffix = test ? Guid.NewGuid().ToString("N") : "";
string name = "TeknoParrot_JVS" + suffix;
NamedPipeServerStream connection;
try
{
    connection = new NamedPipeServerStream(name, PipeDirection.InOut, 1,
        PipeTransmissionMode.Byte, PipeOptions.CurrentUserOnly | PipeOptions.Asynchronous);
}
catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
{
    Console.Error.WriteLine($"{name}: {ex.Message}");
    Environment.ExitCode = 2;
    return;
}
using var pipe = connection;
using var memory = MemoryMappedFile.CreateOrOpen("TeknoParrot_JvsState" + suffix, 64);
using var state = memory.CreateViewAccessor();
using TextWriter log = test ? Console.Out : new StreamWriter(Path.Combine(AppContext.BaseDirectory, "jvs.log")) { AutoFlush = true };
state.Write(0, 0);
var simulatedInput = Controls.Map(default, true, false);
if (test)
{
    using var timeout = new CancellationTokenSource(args.Contains("--live") ? 40000 : 5000);
    var server = Task.Run(Serve);
#if BATTLEPOD_NATIVE_TEST
    if (args.Contains("--cpp"))
    {
        var start = new System.Diagnostics.ProcessStartInfo
        {
            FileName = Path.Combine(AppContext.BaseDirectory, "SerialClient.exe"),
            ArgumentList = { suffix },
            UseShellExecute = false
        };
        if (args.Contains("--ansi")) start.ArgumentList.Add("--ansi");
        if (args.Contains("--wide")) start.ArgumentList.Add("--wide");
        if (args.Contains("--launcher") || args.Contains("--game"))
        {
            start.FileName = Path.Combine(AppContext.BaseDirectory, "OpenSerial.exe");
            start.ArgumentList.Add(args.Contains("--launcher") ? "--launcher" : "--game");
        }
        using var process = System.Diagnostics.Process.Start(start) ?? throw new IOException("SerialClient.exe");
        if (!process.WaitForExit(10000))
        {
            process.Kill();
            throw new TimeoutException("SerialClient.exe");
        }
        if (process.ExitCode != 0) throw new IOException("SerialClient.exe failed");
        if (!server.Wait(2000)) throw new TimeoutException("JVS disconnect");
        Console.WriteLine("Disconnect OK");
        return;
    }
    using var client = Native.Connect(suffix);
#else
    using var client = new NamedPipeClientStream(".", name, PipeDirection.InOut, PipeOptions.Asynchronous);
    client.Connect(2000);
#endif
    using var observer = MemoryMappedFile.OpenExisting("TeknoParrot_JvsState" + suffix);
    using var view = observer.CreateViewAccessor();
    void Exchange(string request, string expected, int addressed)
    {
        client.Write(Convert.FromHexString(request));
        byte[] result = new byte[expected.Length / 2];
        client.ReadExactlyAsync(result, timeout.Token).AsTask().GetAwaiter().GetResult();
        if (Convert.ToHexString(result) != expected || view.ReadInt32(0) != addressed)
            throw new InvalidDataException(request);
#if BATTLEPOD_NATIVE_TEST
        Native.Check(suffix, addressed);
#endif
    }
    Exchange("E0FF03F0D9CBE0FF03F0D9CBE0FF03F101F4", "E00003010105", 1);
    Exchange("E001041112133B", "E00008010131013101319F", 1);
    Exchange("E0010D200103210222063203000000B2", "E0001A010100000000010000000001800080008000800080008000011F", 1);
    var pressed = Controls.Map(new Pad { Buttons = 0x5015, RT = 255, LX = -32768, LY = 32767, RY = 32767 }, true, false);
    if (pressed != new Controls(0, 0xA2, 128, 3, 255, 0, 255))
        throw new InvalidDataException("XInput");
    simulatedInput = pressed;
    Exchange("E0010D200103210222063203000000B2", "E0001A010100A280030100000000018000FF000000FF008000800001C2", 1);
    simulatedInput = Controls.Map(default, true, false);
    Exchange("E0010D200103210222063203000000B2", "E0001A010100000000010000000001800080008000800080008000011F", 1);
    var service = Controls.Map(new Pad { Buttons = 0xC2, RT = 30, LX = 500, LY = 32767, RY = -32768 }, false, true);
    if (service != new Controls(128, 0x50, 0, 0, 255, 128, 0))
        throw new InvalidDataException("Service / axes");
#if BATTLEPOD_NATIVE_TEST
    Native.CheckQueue(client);
    if (args.Contains("--live"))
    {
        int buttons = 0, axes = 0, samples = 0;
        var duration = System.Diagnostics.Stopwatch.StartNew();
        while (duration.ElapsedMilliseconds < 30000)
        {
            var c = controller.Read();
            if (controller.Slot < 0) throw new IOException("XInput disconnected");
            simulatedInput = c;
            var expected = Encode([1,1,c.SystemButtons,c.Main,c.View,c.Weapons,1,0,0,0,0,
                                   1,128,0,c.Throttle,0,c.X,0,c.Y,0,128,0,128,0,1]);
            Exchange("E0010D200103210222063203000000B2", Convert.ToHexString(expected), 1);
            samples++;
            buttons |= c.Weapons;
            axes |= (c.X != 128 ? 1 : 0) | (c.Y != 128 ? 2 : 0) | (c.Throttle != 128 ? 4 : 0);
            if (buttons == 3 && axes == 7 && c == Controls.Map(default, true, false)) break;
            Thread.Sleep(16);
        }
        Console.WriteLine($"XInput {controller.Slot}: samples={samples} A={(buttons&1)!=0} RT={(buttons&2)!=0} X={(axes&1)!=0} Y={(axes&2)!=0} Throttle={(axes&4)!=0}");
    }
#endif
    Exchange("E0FF03F0D9CBE001021114", "E0000401013137", 0);
    client.Dispose();
    server.Wait(timeout.Token);
    Console.WriteLine("OK");
    return;
}
Console.WriteLine("JVS pronto");
if (args is ["--ready", var eventName])
{
    using var ready = EventWaitHandle.OpenExisting(eventName);
    ready.Set();
}
// One launcher invocation owns one connection. Dispose even if ReadByte
// marked the stream broken and IsConnected is already false.
try
{
    using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(60));
    pipe.WaitForConnectionAsync(deadline.Token).GetAwaiter().GetResult();
    Serve();
}
catch (OperationCanceledException) { log.WriteLine("TIMEOUT"); }
catch (IOException ex) { log.WriteLine(ex.Message); }
finally
{
    state.Write(0, 0);
    log.WriteLine("DISCONNECTED");
}

void Serve()
{
    if (test) pipe.WaitForConnection();
    log.WriteLine("CONNECTED");
    var input = new List<byte>();
    bool escape = false;
    int count = 0;
    int previousSlot = -2;
#if BATTLEPOD_LIVE
    var transport = new NativeTransport(pipe, log);
#else
    var transport = pipe;
#endif
    while (transport.ReadByte() is int value && value >= 0)
    {
        if (value == 0xE0) { input.Clear(); escape = false; }
        else if (input.Count == 0) continue;
        else if (escape) { value++; escape = false; }
        else if (value == 0xD0) { escape = true; continue; }
        input.Add((byte)value);
        if (input.Count < 3 || input.Count < input[2] + 3) continue;
        var frame = input.ToArray();
        input.Clear();
        bool trace = ++count <= 200 || count % 1000 == 0;
        if (trace) log.WriteLine($"RX {Convert.ToHexString(frame)}");
        if (frame.Length < 5 || frame[1] is not (1 or 255)) continue;
        if ((byte)frame[1..^1].Sum(x => x) != frame[^1])
        {
            log.WriteLine("CHECKSUM " + Convert.ToHexString(frame));
            continue;
        }
        if (frame[3] == 0xF0) { state.Write(0, 0); continue; }
        byte[] reply;
        var controls = test ? simulatedInput : controller.Read();
        if (!test && controller.Slot != previousSlot)
        {
            previousSlot = controller.Slot;
            log.WriteLine(previousSlot < 0 ? "XINPUT disconnected" : $"XINPUT slot={previousSlot}");
        }
        try { reply = Respond(frame[3..^1], controls); }
        catch (InvalidDataException)
        {
            log.WriteLine("UNSUPPORTED " + Convert.ToHexString(frame));
            reply = Encode([2]);
        }
        transport.Write(reply);
        if (trace) log.WriteLine($"TX {Convert.ToHexString(reply)}");
    }
}

byte[] Respond(byte[] commands, Controls controls)
{
    int offset = 0;
    byte Read() => offset < commands.Length ? commands[offset++] : throw new InvalidDataException();
    var body = new List<byte> { 1 }; // Packet status
    while (offset < commands.Length)
    {
        body.Add(1); // One report per command
        switch (Read())
        {
            case 0xF1:
                if (Read() != 1 || commands.Length != 2) throw new InvalidDataException();
                state.Write(0, 1);
                break;
            case 0x10:
                body.AddRange(Encoding.ASCII.GetBytes("namco ltd.;NA-JV;Ver4.00;JPN,Multipurpose.\0"));
                break;
            case 0x11 or 0x12 or 0x13: body.Add(0x31); break;
            case 0x14:
                body.AddRange(new byte[] { 1,2,24,0, 2,2,0,0, 3,8,10,0, 0x12,20,0,0, 0 });
                break;
            case 0x15:
                while (Read() != 0) { }
                body.AddRange(new byte[] {1,1,5});
                break;
            case 0x20:
                int players = Read(), width = Read();
                if (players > 2 || width > 4) throw new InvalidDataException();
                body.Add(controls.SystemButtons);
                for (int player = 0; player < players; player++)
                    for (int i = 0; i < width; i++)
                        body.Add(player == 0 ? controls.Digital(i) : (byte)0);
                break;
            case 0x21: body.AddRange(new byte[Read() * 2]); break;
            case 0x22:
                int channels = Read();
                if (channels > 8) throw new InvalidDataException();
                for (int i = 0; i < channels; i++) { body.Add(controls.Analog(i)); body.Add(0); }
                break;
            case 0x26: body.AddRange(new byte[Read()]); break;
            case 0x30 or 0x31: offset += 3; break;
            case 0x32 or 0x34: { int n = Read(); offset += n; break; }
            case 0x33: { int n = Read(); offset += n * 2; break; }
            case 0x37: offset += 2; break;
            case 0x70:
                int sub = Read();
                int length = sub switch {
                    0x18 => commands.Length - offset + 2,
                    0x05 when offset < commands.Length => commands[offset],
                    3 or 0x15 or 0x16 => 4,
                    _ => throw new InvalidDataException()
                };
                if (length < 2) throw new InvalidDataException();
                offset += length - 2;
                body.Add((byte)(sub == 3 ? 0 : 1));
                break;
            default: throw new InvalidDataException();
        }
        if (offset > commands.Length || body.Count > 254) throw new InvalidDataException();
    }
    return Encode(body);
}

static byte[] Encode(List<byte> body)
{
    var bytes = new List<byte> { 0, (byte)(body.Count + 1) };
    bytes.AddRange(body);
    bytes.Add((byte)bytes.Sum(x => x));
    var wire = new List<byte> { 0xE0 };
    foreach (byte b in bytes)
    {
        if (b is 0xD0 or 0xE0) { wire.Add(0xD0); wire.Add((byte)(b - 1)); }
        else wire.Add(b);
    }
    return wire.ToArray();
}
