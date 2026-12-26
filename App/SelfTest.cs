using System.ComponentModel;
using System.IO.MemoryMappedFiles;
using System.IO.Pipes;

// Não abre o jogo: usa um canal privado e o próprio BattlePod.exe como alvo.
static class SelfTest
{
    public static void Run(string dll, string gameDll)
    {
        Protocol();
        Console.WriteLine("Protocolo OK");
        Prompt();
        Console.WriteLine("Pergunta OK");
        string self = Environment.ProcessPath!;
        foreach (string target in new[] { dll, gameDll }.Where(File.Exists))
        using (var child = GameProcess.Start(self, "--child", target, Console.WriteLine))
        {
            if (!child.WaitForExit(15000)) { child.Kill(); throw new TimeoutException("Processo de teste"); }
            if (child.ExitCode != 7) throw new InvalidDataException($"Código de saída {child.ExitCode}");
        }
        Console.WriteLine("Carregamento OK");
        try
        {
            using var child = GameProcess.Start(self, "--child", dll + ".inexistente.dll", Console.WriteLine);
            child.Kill();
            throw new InvalidDataException("DLL inexistente foi aceita");
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 126) { Console.WriteLine("Falha detectada OK: " + ex.Message); }
        Console.WriteLine("OK");
    }

    static void Prompt()
    {
        PromptInput none = default, confirm = new(Confirm: true), cancel = new(Cancel: true), left = new(Left: true), right = new(Right: true);
        void Expect(bool? expected, params PromptInput[] steps)
        {
            var decision = new PromptDecision();
            bool? last = null;
            foreach (var step in steps) last = decision.Update(step);
            if (last != expected) throw new InvalidDataException("Pergunta de saída");
        }
        Expect(null, cancel, cancel);                      // Esc ainda pressionado não cancela
        Expect(null, confirm, confirm);                    // A já pressionado não confirma
        Expect(false, cancel, none, cancel);
        Expect(false, none, confirm);                      // Começa em Continuar
        Expect(true, none, left, none, confirm);
        Expect(false, none, left, none, right, none, confirm);
        Expect(true, none, left, none, left, none, confirm); // Não dá a volta
        Expect(false, left, none, confirm);                // Direção já pressionada ao abrir não conta
        Expect(false, none, left, none, cancel);           // Esc volta mesmo com Sair selecionado
        Expect(false, none, left, none, new PromptInput(true, true)); // Empate continua no jogo
        string images = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "BattlePod")).FullName;
        StartMenu.Save(Path.Combine(images, "menu.png"), false);
        StartMenu.Save(Path.Combine(images, "menu-iniciando.png"), true);
        ExitPrompt.Save(Path.Combine(images, "prompt.png"), false);
        ExitPrompt.Save(Path.Combine(images, "prompt-sair.png"), true);
    }

    static void Protocol()
    {
        string suffix = Guid.NewGuid().ToString("N");
        var simulated = Controls.Map(default, true, false);
        using var server = new JvsServer(suffix, TextWriter.Null, () => (simulated, 0));
        var serving = Task.Run(() => server.Run(TimeSpan.FromSeconds(5)));
        // Duas conexões seguidas: o RSLauncher pode reabrir o jogo.
        for (int connection = 0; connection < 2; connection++) Connection(suffix, value => simulated = value);
        if (serving.IsCompleted) throw new InvalidDataException("Servidor parou após a desconexão");
        server.Stop();
        if (!serving.Wait(3000)) throw new TimeoutException("Parada do servidor JVS");
        if (serving.Result is string failure) throw new IOException(failure);
    }

    static void Connection(string suffix, Action<Controls> simulate)
    {
        using var timeout = new CancellationTokenSource(10000);
        using var client = new NamedPipeClientStream(".", "TeknoParrot_JVS" + suffix, PipeDirection.InOut, PipeOptions.Asynchronous);
        client.Connect(2000);
        using var observer = MemoryMappedFile.OpenExisting("TeknoParrot_JvsState" + suffix);
        using var view = observer.CreateViewAccessor();
        void Exchange(string request, string expected, int addressed)
        {
            client.Write(Convert.FromHexString(request));
            var result = new byte[expected.Length / 2];
            client.ReadExactlyAsync(result, timeout.Token).AsTask().GetAwaiter().GetResult();
            if (Convert.ToHexString(result) != expected || view.ReadInt32(0) != addressed)
                throw new InvalidDataException(request + " -> " + Convert.ToHexString(result));
        }
        // Mesmos vetores do autoteste do servidor validado.
        const string poll = "E0010D200103210222063203000000B2";
        const string neutral = "E0001A010100000000010000000001800080008000800080008000011F";
        Exchange("E0FF03F0D9CBE0FF03F0D9CBE0FF03F101F4", "E00003010105", 1);
        Exchange("E001041112133B", "E00008010131013101319F", 1);
        Exchange(poll, neutral, 1);
        simulate(Controls.Map(new Pad { Buttons = 0x5015, RT = 255, LX = -32768, LY = 32767, RY = 32767 }, true, false));
        Exchange(poll, "E0001A010100A280030100000000018000FF000000FF008000800001C2", 1);
        simulate(Controls.Map(default, true, false));
        Exchange(poll, neutral, 1);
        Exchange("E0FF03F0D9CBE001021114", "E0000401013137", 0);
    }
}
