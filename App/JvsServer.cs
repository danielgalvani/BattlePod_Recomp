using System.IO.MemoryMappedFiles;
using System.IO.Pipes;
using System.Text;

// Servidor de uma conexão por vez; o RSLauncher pode reabrir o jogo, que se conecta de novo. Respond e Encode foram copiados de JvsStandalone/Program.cs.
sealed class JvsServer : IDisposable
{
    readonly NamedPipeServerStream pipe;
    readonly MemoryMappedFile memory;
    readonly MemoryMappedViewAccessor state;
    readonly TextWriter log;
    readonly Func<(Controls Controls, int Slot)> read;
    readonly CancellationTokenSource stop = new();

    public JvsServer(string suffix, TextWriter log, Func<(Controls, int)> read)
    {
        this.log = log;
        this.read = read;
        pipe = new NamedPipeServerStream("TeknoParrot_JVS" + suffix, PipeDirection.InOut, 1,
            PipeTransmissionMode.Byte, PipeOptions.CurrentUserOnly | PipeOptions.Asynchronous);
        memory = MemoryMappedFile.CreateOrOpen("TeknoParrot_JvsState" + suffix, 64);
        state = memory.CreateViewAccessor();
        state.Write(0, 0);
    }

    // Atende até Stop(). Retorna null no fim normal ou a descrição da falha.
    public string? Run(TimeSpan connectTimeout)
    {
        bool served = false;
        try
        {
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
            deadline.CancelAfter(connectTimeout);
            pipe.WaitForConnectionAsync(deadline.Token).GetAwaiter().GetResult();
            while (true)
            {
                served = true;
                ServeOne();
                pipe.Disconnect();
                pipe.WaitForConnectionAsync(stop.Token).GetAwaiter().GetResult();
            }
        }
        catch (Exception) when (served && stop.IsCancellationRequested) { return null; }
        catch (OperationCanceledException)
        {
            log.WriteLine("TIMEOUT");
            return "o jogo não se conectou ao servidor.";
        }
        catch (IOException ex)
        {
            log.WriteLine(ex.Message);
            return ex.Message;
        }
    }

    void ServeOne()
    {
        try { Serve(); }
        // 109, 232 e 233: o jogo fechou a conexão.
        catch (IOException ex) when (ex.Message is "Native write 109" or "Native write 232" or "Native write 233")
        {
            log.WriteLine(ex.Message);
        }
        finally
        {
            state.Write(0, 0);
            log.WriteLine("DISCONNECTED");
        }
    }

    public void Stop() { stop.Cancel(); pipe.Dispose(); }
    public void Dispose() { pipe.Dispose(); state.Dispose(); memory.Dispose(); stop.Dispose(); }

    int coins;
    bool coinDown;

    void Serve()
    {
        log.WriteLine("CONNECTED");
        var transport = new NativeTransport(pipe, log);
        var input = new List<byte>();
        bool escape = false;
        int count = 0, previousSlot = -2;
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
            var (controls, slot) = read();
            if (controls.Coin && !coinDown && coins < 0x3FFF) { coins++; log.WriteLine($"COIN {coins}"); }
            coinDown = controls.Coin;
            if (slot != previousSlot)
            {
                previousSlot = slot;
                log.WriteLine(slot < 0 ? "XINPUT disconnected" : $"XINPUT slot={slot}");
            }
            byte[] reply;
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
                case 0x21: // Contador de fichas; só a primeira entrada é usada
                    int slots = Read();
                    for (int i = 0; i < slots; i++) { int total = i == 0 ? coins : 0; body.Add((byte)(total >> 8 & 0x3F)); body.Add((byte)total); }
                    break;
                case 0x22:
                    int channels = Read();
                    if (channels > 8) throw new InvalidDataException();
                    for (int i = 0; i < channels; i++) { body.Add(controls.Analog(i)); body.Add(0); }
                    break;
                case 0x26: body.AddRange(new byte[Read()]); break;
                case 0x30: // O jogo desconta as fichas que já contou
                    int entry = Read(), used = Read() << 8;
                    used |= Read();
                    if (entry == 1) coins = Math.Max(0, coins - used);
                    break;
                case 0x31: offset += 3; break;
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

    public static byte[] Encode(List<byte> body)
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
}
