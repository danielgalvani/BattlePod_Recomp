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
        Menu();
        Console.WriteLine("Menu OK. Placas: " + string.Join(" | ", Graphics.List().Select(gpu => gpu.Name)));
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
        StartMenu.Save(Path.Combine(images, "menu.png"), false, -1, "Placa de vídeo dedicada", "Placa de vídeo integrada");
        StartMenu.Save(Path.Combine(images, "menu-lista.png"), false, 0, "Placa de vídeo dedicada", "Placa de vídeo integrada");
        StartMenu.Save(Path.Combine(images, "menu-resolucao.png"), false, 1, "Placa de vídeo dedicada", "Placa de vídeo integrada");
        StartMenu.Save(Path.Combine(images, "menu-tela.png"), false, 2, "Placa de vídeo dedicada", "Placa de vídeo integrada");
        StartMenu.Save(Path.Combine(images, "menu-uma-placa.png"), false, -1, "Placa de vídeo integrada");
        StartMenu.Save(Path.Combine(images, "menu-iniciando.png"), true, -1, "Placa de vídeo dedicada", "Placa de vídeo integrada");
        ExitPrompt.Save(Path.Combine(images, "prompt.png"), false);
        ExitPrompt.Save(Path.Combine(images, "prompt-sair.png"), true);
    }

    static void Menu()
    {
        PromptInput none = default, confirm = new(Confirm: true), cancel = new(Cancel: true), up = new(Up: true), down = new(Down: true);
        void Expect(MenuAction action, int selected, int gpus, params PromptInput[] steps)
        {
            var state = new MenuState([gpus], [0], 2, 0);
            var last = MenuAction.None;
            foreach (var step in steps) { state.Update(none); last = state.Update(step); }
            if (last != action || state.Selected(0) != selected) throw new InvalidDataException("Menu inicial");
        }
        Expect(MenuAction.Start, 0, 2, confirm);                               // Começa no botão
        Expect(MenuAction.Close, 0, 2, cancel);
        Expect(MenuAction.Start, 1, 2, up, up, confirm, down, confirm, down, down, confirm); // Troca a placa e inicia
        Expect(MenuAction.None, 0, 2, up, up, confirm, down, cancel);              // Esc na lista não troca nem fecha
        Expect(MenuAction.None, 1, 2, up, up, confirm, down, down, down, confirm); // Não passa do fim
        Expect(MenuAction.Start, 0, 1, up, up, down, confirm);                           // Com uma placa não há lista
        Expect(MenuAction.Start, 0, 0, up, up, down, confirm);
        var two = new MenuState([1, 4], [0, 2], 2, 0); // Uma placa: sobe só até a resolução
        foreach (var step in new[] { up, up, up, confirm, down, confirm, down, down }) { two.Update(none); two.Update(step); }
        two.Update(none);
        if (two.Selected(1) != 3 || two.Selected(0) != 0 || two.Update(confirm) != MenuAction.Start) throw new InvalidDataException("Lista de resolução");
        var modes = new MenuState([1], [0], 3, 0); // Esquerda/direita só na linha das opções
        PromptInput left = new(Left: true), right = new(Right: true);
        foreach (var (step, radio) in new[] { (right, 0), (up, 0), (right, 1), (right, 2), (right, 2), (left, 1), (confirm, 2), (confirm, 0) })
        {
            modes.Update(none);
            if (modes.Update(step) != MenuAction.None || modes.Radio != radio) throw new InvalidDataException("Modo de tela");
        }
        if (Resolution.Apply("borderless", "1280x720", new(2560, 1600)) != ("2560x1600", "1280x720") ||
            Resolution.Apply("windowed", "1280x720", new(2560, 1600)) != ("1280x720", null) ||
            Resolution.Apply("fullscreen", "1280x720", new(2560, 1600)) != ("2560x1600", "1280x720")) throw new InvalidDataException("Tamanhos do modo");
        var sizes = Resolution.List(new(2560, 1600));
        if (sizes.Count != 4 || sizes[^1] != "2560x1440" || Resolution.Pick(sizes, null) != 2 || Resolution.Pick(sizes, "2560x1440") != 3 ||
            Resolution.Pick(sizes, "3840x2160") != 2 || Resolution.Pick(Resolution.List(new(1366, 768)), null) != 0 || Resolution.List(new(800, 600)).Count != 1)
            throw new InvalidDataException("Resoluções");
        string folder = Directory.CreateTempSubdirectory("BattlePod").FullName;
        try
        {
            bool blocked = !Resolution.Camera(folder);
            Resolution.Save(folder, "1280x720", "windowed");
            blocked &= Resolution.Load(folder, "Camera") == "off" && !Resolution.Camera(folder);
            File.WriteAllText(Path.Combine(folder, "BattlePod.ini"), "[BattlePod]\r\nCamera=on\r\n");
            Resolution.Save(folder, "1600x900", "borderless");
            if (!blocked || !Resolution.Camera(folder) || Resolution.Load(folder, "Resolution") != "1600x900") throw new InvalidDataException("Câmera");
        }
        finally { Directory.Delete(folder, true); }
        var held = new MenuState([2], [0], 2, 0);
        if (held.Update(confirm) != MenuAction.None) throw new InvalidDataException("Botão já pressionado");
        if (Graphics.Merge(null, 2) != "GpuPreference=2;" || Graphics.Parse("A=1;GpuPreference=1;") != 1 || Graphics.Parse(null) != 0 ||
            Graphics.Merge("SwapEffectUpgradeEnable=1;SpecificAdapter=1&2&3;GpuPreference=2;", 1) != "SwapEffectUpgradeEnable=1;GpuPreference=1;")
            throw new InvalidDataException("Preferência de placa");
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
