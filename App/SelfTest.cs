using System.ComponentModel;
using System.IO.MemoryMappedFiles;
using System.IO.Pipes;
using System.Runtime.InteropServices;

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
        Joysticks();
        Install();
        Console.WriteLine("Instalação OK. Componentes ausentes: " + string.Join(", ", GamePackage.MissingComponents().DefaultIfEmpty("nenhum")));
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
        MenuPage[] Pages(params string[] gpus) => [
            new(() => Texts.General, new MenuItem(() => Texts.LanguageTitle, MenuKind.List, GameOptions.Language.Names, Texts.Language, index => Texts.Language = index)),
            new(() => Texts.Game, new MenuItem(() => Texts.Difficulty, MenuKind.List, GameOptions.Difficulty.Names, 1), new MenuItem(() => Texts.Volume, MenuKind.Slider, GameOptions.Volume.Names, 10),
                new MenuItem(() => Texts.DemoVolume, MenuKind.Slider, GameOptions.DemoVolume.Names, 4),
                new MenuItem(() => Texts.FreePlay, MenuKind.Switch, GameOptions.FreePlay.Names, 0),
                new MenuItem(() => Texts.OperatorMenu, MenuKind.Switch, () => Texts.OnOff, 1)),
            new ControlsPage(images).Page,
            new(() => Texts.Graphics, new MenuItem(() => Texts.Gpu, MenuKind.List, () => gpus, 0), new MenuItem(() => Texts.Aspect, MenuKind.Radio, () => Resolution.Aspects(new(2560, 1600)), 0), new MenuItem(() => Texts.Resolution, MenuKind.List, () => Resolution.List(new(2560, 1600), "16:9"), 2),
                new MenuItem(() => Texts.Screen, MenuKind.Radio, () => Texts.Modes, 1))];
        string[] both = ["NVIDIA GeForce RTX", "Intel UHD Graphics"];
        void Picture(string name, string[] gpus, Action<MenuState>? prepare = null, bool busy = false) => StartMenu.Save(Path.Combine(images, name), Pages(gpus), prepare, busy);
        Picture("menu.png", both);
        Picture("menu-lista.png", both, state => { state.ShowPage(3); state.OpenList(0); });
        Picture("menu-resolucao.png", both, state => { state.ShowPage(3); state.OpenList(2); });
        Picture("menu-tela.png", both, state => { state.ShowPage(3); state.Set(3, 1); });
        Picture("menu-uma-placa.png", ["Intel UHD Graphics"], state => state.ShowPage(2));
        Picture("menu-controles.png", both, state => { state.ShowPage(2); state.Activate(7); });
        Picture("menu-iniciando.png", both, busy: true);
        Picture("menu-jogo.png", both, state => { state.ShowPage(1); state.Set(1, 10); });
        Picture("menu-dificuldade.png", both, state => { state.ShowPage(1); state.OpenList(0); });
        Picture("menu-chaves.png", both, state => { state.ShowPage(1); state.Activate(3); state.Activate(4); });
        Picture("menu-geral.png", both, state => { state.ShowPage(1); state.Set(0, 1); state.ShowPage(0); });
        ExitPrompt.Save(Path.Combine(images, "prompt-sair.png"), true);
        string joystick = Directory.CreateDirectory(Path.Combine(images, "hotas")).FullName;
        File.WriteAllText(Path.Combine(joystick, "BattlePod.ini"), "[BattlePod]\r\nController=hotas\r\nHotasThrottle=-axis3@TWCS Throttle\r\nHotasFire=button12@Thrustmaster T.16000M FCS Flight Stick\r\nHotasView=hat1left@T.16000M\r\n");
        for (int i = 0; i < Texts.Languages.Length; i++)
        {
            Texts.Language = i;
            string code = GameOptions.Language.Values[i];
            Picture($"menu-{code}-1.png", both, state => state.OpenList(0));
            Picture($"menu-{code}-2.png", both, state => { state.ShowPage(1); state.OpenList(0); state.CloseList(); });
            Picture($"menu-{code}-3.png", both, state => { state.ShowPage(3); state.Set(1, 1); });
            foreach (var (number, focus) in new[] { (5, 0), (6, 1), (7, 3), (8, 4) }) // HOTAS: escolha, eixo, acelerador e botão
                StartMenu.Save(Path.Combine(images, $"menu-{code}-{number}.png"), [new ControlsPage(joystick, () => null).Page],
                    state => { if (focus == 0) state.OpenList(0); else state.Activate(focus); });
            Picture($"menu-{code}-4.png", both, state => { state.ShowPage(2); state.Activate(2); });
            ExitPrompt.Save(Path.Combine(images, $"prompt-{code}.png"), false);
        }
        // Escolher o idioma troca os textos na hora; o português usa o inglês do jogo.
        Texts.Language = 0;
        var pages = Pages(both);
        var menu = new MenuState(pages);
        menu.OpenList(0);
        menu.Choose(5);
        if (pages[1].Title != "JOGO" || pages[1].Items[0].Options[1] != "Fácil" || Texts.Start != "Iniciar jogo" || GameOptions.Language.Codes[5] != 0)
            throw new InvalidDataException("Idioma do menu");
        Texts.Language = 0;
    }

    static void Menu()
    {
        PromptInput none = default, confirm = new(Confirm: true), cancel = new(Cancel: true), up = new(Up: true), down = new(Down: true),
            left = new(Left: true), right = new(Right: true), next = new(Next: true), previous = new(Previous: true), start = new(Start: true);
        static MenuItem Item(MenuKind kind, int count, int selected = 0) => new(() => "", kind, () => Enumerable.Range(0, count).Select(i => i.ToString()).ToArray(), selected);
        static MenuState State(int gpus) => new(new(() => "G", Item(MenuKind.List, gpus), Item(MenuKind.List, 4, 2), Item(MenuKind.Radio, 3)),
            new(() => "J", Item(MenuKind.List, 5, 1), Item(MenuKind.Slider, 16, 10), Item(MenuKind.Slider, 16, 10)), new(() => "O", Item(MenuKind.List, 5)));
        // Escolhas esperadas de todas as seções, na ordem dos itens.
        void Expect(string name, MenuAction action, string values, int gpus, params PromptInput[] steps)
        {
            var state = State(gpus);
            var last = MenuAction.None;
            foreach (var step in steps) { state.Update(none); last = state.Update(step); }
            string found = string.Join(" ", state.Pages.SelectMany(page => page.Items).Select(item => item.Selected));
            if (last != action || found != values) throw new InvalidDataException($"Menu inicial, {name}: {last} {found}");
        }
        var chave = Item(MenuKind.Switch, 2, 1);
        var chaves = new MenuState(new MenuPage(() => "C", Item(MenuKind.List, 2), chave));
        void Chave(PromptInput step, int expected)
        {
            chaves.Update(none); chaves.Update(step);
            if (chave.Selected != expected) throw new InvalidDataException("Menu inicial, chave");
        }
        Chave(up, 1); Chave(left, 1); Chave(right, 0); Chave(right, 0); Chave(left, 1); Chave(confirm, 0); Chave(confirm, 1);
        const string initial = "0 2 0 1 10 10 0";
        Expect("começa no botão", MenuAction.Start, initial, 2, confirm);
        Expect("fechar", MenuAction.Close, initial, 2, cancel);
        Expect("troca a placa e inicia", MenuAction.Start, "1 2 0 1 10 10 0", 2, up, up, up, confirm, down, confirm, down, down, down, confirm);
        Expect("Esc na lista não troca nem fecha", MenuAction.None, initial, 2, up, up, up, confirm, down, cancel);
        Expect("não passa do fim", MenuAction.None, "0 3 0 1 10 10 0", 2, up, up, confirm, down, down, down, confirm);
        Expect("modo de tela", MenuAction.None, "0 2 2 1 10 10 0", 2, right, up, right, right, right);
        Expect("modo de tela com A dá a volta", MenuAction.None, initial, 2, up, confirm, confirm, confirm);
        Expect("com uma placa pula a lista", MenuAction.None, initial, 1, up, up, up, confirm, confirm, cancel);
        Expect("inicia de outra seção", MenuAction.Start, initial, 2, next, next, confirm);
        Expect("Start inicia de qualquer item", MenuAction.Start, "0 2 0 1 10 9 0", 2, next, up, left, start);
        Expect("Start com lista aberta não troca", MenuAction.Start, initial, 2, up, up, confirm, down, start);
        Expect("dificuldade", MenuAction.None, "0 2 0 2 10 10 0", 2, next, up, up, up, confirm, down, confirm);
        Expect("idioma", MenuAction.None, "0 2 0 1 10 10 1", 2, next, next, next, up, confirm, down, confirm);
        Expect("seções pela linha do alto", MenuAction.None, "0 2 0 2 10 10 0", 2, up, up, up, up, right, down, confirm, down, confirm);
        Expect("volta de seção", MenuAction.None, "0 2 1 1 10 10 0", 2, next, next, previous, previous, previous, up, right);
        var hold = State(2); // Segurar move o volume até o fim e não passa
        foreach (var step in new[] { none, next, none, up, none }) hold.Update(step);
        for (int i = 0; i < 60; i++) hold.Update(right);
        if (hold.Items[2].Selected != 15) throw new InvalidDataException("Volume segurado");
        var held = State(2);
        if (held.Update(start with { Confirm = true }) != MenuAction.None) throw new InvalidDataException("Botão já pressionado");
        if (Resolution.Apply("borderless", "1280x720", new(2560, 1600)) != ("2560x1600", "1280x720") ||
            Resolution.Apply("windowed", "1280x720", new(2560, 1600)) != ("1280x720", null) || Resolution.Apply("windowed", "2560x1080", new(2560, 1600)) != ("2560x1080", "3520x1485") ||
            Resolution.Apply("fullscreen", "1280x720", new(2560, 1600)) != ("2560x1600", "1280x720")) throw new InvalidDataException("Tamanhos do modo");
        var sizes = Resolution.List(new(2560, 1600), "16:9");
        var aspects = Resolution.Aspects(new(2560, 1600));
        if (sizes.Count != 4 || sizes[^1] != "2560x1440" || Resolution.Pick(sizes, null) != 2 || Resolution.Pick(sizes, "2560x1440") != 3 ||
            Resolution.Pick(sizes, "3840x2160") != 2 || Resolution.Pick(Resolution.List(new(1366, 768), "16:9"), null) != 0 || Resolution.List(new(800, 600), "16:9").Count != 1)
            throw new InvalidDataException("Resoluções");
        if (!aspects.SequenceEqual(["16:9", "21:9", "32:9"]) || Resolution.Aspects(new(1920, 1080)).Count != 1 || Resolution.Aspects(new(800, 600)).Count != 1 ||
            Resolution.Aspect(aspects, null) != 0 || Resolution.Aspect(aspects, "1600x900") != 0 || Resolution.Aspect(aspects, "2560x1080") != 1 ||
            Resolution.Aspect(Resolution.Aspects(new(1920, 1080)), "2560x1080") != 0 || !Resolution.List(new(2560, 1600), "21:9").SequenceEqual(["2560x1080"]) ||
            Resolution.List(new(3440, 1440), "21:9") is not { Count: 2 } wide || Resolution.Pick(wide, "1920x1080") != 1)
            throw new InvalidDataException("Proporções");
        string folder = Directory.CreateTempSubdirectory("BattlePod").FullName;
        try
        {
            string file = Path.Combine(folder, "BattlePod.ini");
            bool ok = !Settings.Camera(folder);
            Settings.Save(folder, ("Resolution", "1280x720"));
            ok &= Settings.Load(folder, "Camera") == "off" && !Settings.Camera(folder) && Settings.Load(folder, "Resolution") == "1280x720";
            File.WriteAllText(file, "[BattlePod]\r\nCamera=on\r\nOutra=1\r\nDifficulty=HARD\r\nLanguage=XXX\r\n");
            Settings.Save(folder, ("Resolution", "1600x900"), ("Volume", "7"));
            ok &= Settings.Camera(folder) && Settings.Load(folder, "Resolution") == "1600x900" && Settings.Load(folder, "Outra") == "1";
            if (!ok) throw new InvalidDataException("BattlePod.ini");
            GameOptions.Apply(folder);
            string? Sent(GameOption option) => Environment.GetEnvironmentVariable(option.Environment);
            ok = Sent(GameOptions.Difficulty) == "3" && Sent(GameOptions.Volume) == "7" && Sent(GameOptions.DemoVolume) == null && Sent(GameOptions.Language) == null;
            // Sem escolha no .ini, vale a cópia mais nova do menu de operador.
            foreach (var (drive, counter, value) in new[] { ("f", 9, 4), ("g", 10, 5) })
            {
                string path = Directory.CreateDirectory(Path.Combine(folder, "Launcher", "OpenParrot", drive, "TestModeData.bin")).FullName;
                using var data = new BinaryWriter(File.Create(Path.Combine(path, "TestModeData.bin")));
                data.Write(0x31647673); data.Write(counter); data.Write(new byte[44]);
                foreach (var (name, type, number) in new[] { ("varSettingLanguageIndex", 3, 1), ("varSettingLanguage", 3, value), ("varFreePlay", 11, 0xFFFF) })
                { data.Write(System.Text.Encoding.ASCII.GetBytes(name + "\0")); data.Write(type); data.Write(0); data.Write((long)number); data.Write(0L); }
            }
            ok &= GameOptions.Current(folder, GameOptions.Language) == 2 && GameOptions.Current(folder, GameOptions.DemoVolume) == 10 && GameOptions.Current(folder, GameOptions.Difficulty) == 3;
            foreach (var option in GameOptions.All)
            {
                ok &= option.Values.Length == option.Names().Length && option.Values.Length == option.Codes.Length;
                Environment.SetEnvironmentVariable(option.Environment, null);
            }
            if (!ok) throw new InvalidDataException("Opções do jogo");
        }
        finally { Directory.Delete(folder, true); }
        ControlSettings();
        if (Graphics.Merge(null, 2) != "GpuPreference=2;" || Graphics.Parse("A=1;GpuPreference=1;") != 1 || Graphics.Parse(null) != 0 ||
            Graphics.Merge("SwapEffectUpgradeEnable=1;SpecificAdapter=1&2&3;GpuPreference=2;", 1) != "SwapEffectUpgradeEnable=1;GpuPreference=1;")
            throw new InvalidDataException("Preferência de placa");
    }

    // HOTAS falso, criado pelo próprio SDL só dentro deste processo.
    static void Joysticks()
    {
        void Check(bool ok, string name) { if (!ok) throw new InvalidDataException("HOTAS: " + name); }
        Check(HotasInput.Parse("-Axis3@TWCS Throttle") == new HotasInput("axis", 3, true, 0, "TWCS Throttle") && HotasInput.Parse(" hat1left ") == new HotasInput("hat", 1, false, 8) &&
            HotasInput.Parse("button12 @ T.16000M") == new HotasInput("button", 12, false, 0, "T.16000M"), "comandos");
        Check(new[] { null, "", "axis", "axis0", "-button1", "hat1", "button1up", "eixo1" }.All(text => HotasInput.Parse(text) == null), "comandos inválidos");

        string folder = Directory.CreateTempSubdirectory("BattlePod").FullName;
        var lines = new List<string>();
        void Log(string line) { lock (lines) lines.Add(line); }
        try
        {
            Check(!HotasSettings.Enabled(folder), "desligado por padrão");
            using (var reader = new HotasReader(HotasSettings.Load(folder, Log), Log, simulated: true))
            {
                Controls Read() => Controls.Map(new Pad { Buttons = 0x40, LX = 32767 }, true, false).With(reader.Poll(), 1000);
                Check(Read() is { X: 255, Y: 128, Throttle: 128, SystemButtons: 128, Weapons: 0 }, "sem aparelho, vale o controle");
                uint stick = Sdl.Attach("Manche de teste", Sdl.FlightStick, 4, 12, 1), lever = Sdl.Attach("Acelerador de teste", Sdl.Throttle, 3, 2, 0);
                uint gamepad = Sdl.Attach("Controle de teste", Sdl.Gamepad, 6, 12, 0);
                Check(Sdl.Attach("Canal vazio", 0, 0, 0, 0) != 0, "aparelho vazio: " + Sdl.Error);
                IntPtr hand = Sdl.SDL_OpenJoystick(stick), throttle = Sdl.SDL_OpenJoystick(lever);
                Check(hand != 0 && throttle != 0 && gamepad != 0, "aparelhos virtuais: " + Sdl.Error);
                Thread.Sleep(520); // Prazo para procurar aparelhos novos
                Check(Read() is { X: 128, Y: 128, Throttle: 128 } && reader.Names.Order().SequenceEqual(["Acelerador de teste", "Manche de teste"]), "conexão: " + string.Join(", ", reader.Names));
                Sdl.SDL_SetJoystickVirtualAxis(hand, 0, -32768);
                Sdl.SDL_SetJoystickVirtualAxis(hand, 1, -32768);     // Para a frente
                Sdl.SDL_SetJoystickVirtualAxis(throttle, 2, -32768); // Todo para a frente
                Sdl.SDL_SetJoystickVirtualButton(hand, 0, true);
                Sdl.SDL_SetJoystickVirtualButton(hand, 4, true);
                var all = Read();
                var same = Controls.Map(new Pad { LX = -32768, LY = 32767, RY = 32767, RT = 255, Buttons = 0x60 }, true, false);
                Check(all == same, $"mesmo resultado do controle: {all} {same}");
                Sdl.SDL_SetJoystickVirtualAxis(throttle, 2, 32767);
                Sdl.SDL_SetJoystickVirtualAxis(hand, 0, 900);        // Dentro da zona morta
                Check(Read() is { Throttle: 0, X: 128 }, "freio e zona morta");
                Check(lines.Contains("HOTAS: usado: axis3@Acelerador de teste") && lines.Contains("HOTAS: usado: button5@Manche de teste") && lines.Exists(line => line.Contains("ignorado: Controle de teste")), "registro");
                Sdl.SDL_CloseJoystick(throttle);
                Sdl.SDL_DetachVirtualJoystick(lever);
                Read();
                Check(Read() is { Throttle: 128, X: 128, Weapons: 2 } && reader.Names.Length == 1, "acelerador desconectado");
                Sdl.SDL_CloseJoystick(hand);
                Sdl.SDL_DetachVirtualJoystick(stick);
                Read();
                Check(Read() is { X: 255, Throttle: 128, Weapons: 0, Coin: false } && reader.Names.Length == 0, "desconectado, volta ao controle");
            }
            File.WriteAllText(Path.Combine(folder, "BattlePod.ini"), "[BattlePod]\r\nController=HOTAS\r\nHotasThrottle=-axis4\r\nHotasX=axis1@pad\r\nHotasFire=hat1up\r\nHotasStart=axis2\r\nHotasDeadzone=0\r\n");
            Check(HotasSettings.Enabled(folder), "ligado no arquivo");
            var settings = HotasSettings.Load(folder, Log);
            Check(settings.DeadZone == 0 && settings.Inputs[6] == null && lines.Exists(line => line.Contains("HotasStart=axis2")), "linha inválida");
            using (var reader = new HotasReader(settings, Log, simulated: true))
            {
                uint stick = Sdl.Attach("Joystick simples", Sdl.FlightStick, 4, 4, 1), pad = Sdl.Attach("Meu Pad", Sdl.Gamepad, 6, 12, 0);
                IntPtr hand = Sdl.SDL_OpenJoystick(stick), other = Sdl.SDL_OpenJoystick(pad);
                Sdl.SDL_SetJoystickVirtualAxis(hand, 3, 32767);
                Sdl.SDL_SetJoystickVirtualAxis(other, 0, 32767);
                Sdl.SDL_SetJoystickVirtualHat(hand, 0, 1);
                reader.Poll();
                Check(reader.Poll() is { Throttle: 32767, X: 32767, Y: 0, Fire: true, Start: false }, "comandos do arquivo");
                Sdl.SDL_CloseJoystick(hand);
                Sdl.SDL_CloseJoystick(other);
            }
            // Configuração inteira pelo menu, com o HOTAS virtual.
            string ini = Path.Combine(folder, "BattlePod.ini");
            File.WriteAllText(ini, "[BattlePod]\r\n");
            using (var controls = new ControlsPage(folder, () => new Hotas(folder, Log, simulated: true)))
            {
                var menu = new MenuState(controls.Page);
                void Until(Func<bool> done, string name)
                {
                    for (int i = 0; i < 300 && !done(); i++) { menu.Update(default); Thread.Sleep(10); }
                    Check(done(), "menu, " + name);
                }
                Check(controls.Page.Items.Length == 9 && controls.Hotas == null && controls.Values.All(value => !value.Item1.StartsWith("Hotas")), "menu, Xbox por padrão");
                menu.OpenList(0); menu.Choose(1);
                Check(controls.Page.Items.Length == 10 && controls.Page.Items[1].Options[0] == "Automatic" && menu.Items[0].Options[1].Contains("none"), "menu, lista do HOTAS");
                Until(() => lines.Count > 0 || Sdl.Error == "", "SDL");
                Thread.Sleep(100); // O SDL abre na outra thread
                uint stick = Sdl.Attach("Manche", Sdl.FlightStick, 4, 12, 1), lever = Sdl.Attach("Alavanca Throttle", Sdl.Throttle, 6, 4, 0);
                IntPtr hand = Sdl.SDL_OpenJoystick(stick), throttle = Sdl.SDL_OpenJoystick(lever);
                int view = menu.View.Item6;
                Until(() => controls.Hotas!.Names.Length == 2, "aparelhos");
                Check(menu.View.Item6 != view && controls.Page.Items[3].Options[0] == "Automatic (Axis 3)", "menu, aviso de conexão");
                menu.Activate(3);                                       // Acelerador: recua antes de empurrar
                Sdl.SDL_SetJoystickVirtualAxis(throttle, 4, -30000);
                Thread.Sleep(150);
                Sdl.SDL_SetJoystickVirtualAxis(throttle, 4, 30000);
                Until(() => menu.Capture < 0, "acelerador");
                menu.Activate(1);                                       // Mira de lado, no eixo que era o vertical
                Thread.Sleep(50);
                Sdl.SDL_SetJoystickVirtualAxis(hand, 1, 32767);
                Until(() => menu.Capture < 0, "mira");
                menu.Activate(2);                                       // Soltar o eixo anterior não vale como comando
                Sdl.SDL_SetJoystickVirtualAxis(hand, 1, 0);
                Thread.Sleep(600); menu.Update(default);
                Check(menu.Capture == 2, "menu, volta ao centro");
                menu.Update(new PromptInput(Cancel: true, Escape: true));
                Sdl.SDL_SetJoystickVirtualButton(hand, 1, true);        // O botão 2 era a arma secundária
                Thread.Sleep(50);
                menu.Activate(4);
                Thread.Sleep(100); menu.Update(default);
                Check(menu.Capture == 4, "menu, botão já apertado");
                Sdl.SDL_SetJoystickVirtualButton(hand, 1, false);
                Thread.Sleep(50);
                Sdl.SDL_SetJoystickVirtualButton(hand, 1, true);
                Until(() => menu.Capture < 0, "botão");
                Settings.Save(folder, controls.Values);
                string[] saved = [.. HotasSettings.Keys.Select(key => Settings.Load(folder, key)!)];
                Check(saved.SequenceEqual(["axis2@Manche", "axis1@Manche", "-axis5@Alavanca Throttle", "button2@Manche", "button1@Manche", "auto", "auto", "auto"]) && HotasSettings.Enabled(folder), "menu, arquivo: " + string.Join(" ", saved));
                menu.Activate(9);
                Check(controls.Page.Items[3].Options[0] == "Automatic (Axis 3)", "menu, restaurar");
                menu.Set(0, 0);
                Check(controls.Page.Items.Length == 9 && controls.Values.Contains(("Controller", "xbox")), "menu, volta ao Xbox");
                Sdl.SDL_CloseJoystick(hand);
                Sdl.SDL_CloseJoystick(throttle);
            }
            File.WriteAllText(ini, "[BattlePod]\r\nController=hotas\r\n");
            // Com os aparelhos de verdade do computador: precisa ao menos abrir e fechar sem erro.
            lines.Clear();
            using (new Hotas(folder, Log)) Thread.Sleep(700);
            Check(!lines.Exists(line => line.Contains("desligado")), string.Join("; ", lines));
            Console.WriteLine("HOTAS OK. " + string.Join("; ", lines.Where(line => line.Contains("conectado") || line.Contains("ignorado")).DefaultIfEmpty("Nenhum aparelho")));
        }
        finally { Directory.Delete(folder, true); }
    }

    // Pacotes pequenos e falsos, com a mesma organização do jogo.
    static void Install()
    {
        string folder = Directory.CreateTempSubdirectory("BattlePod").FullName;
        void Check(bool ok, string name) { if (!ok) throw new InvalidDataException("Instalação: " + name); }
        try
        {
            string[] game = ["Launcher/RSLauncher.exe", "Launcher/Data/a.txt", "Binaries/Win64/SWArcGame-Win64-Shipping.exe", "init.txt", "vazio.bin"];
            string[] ours = ["init.ps1", "Launcher/setip.ps1", "BattlePod.exe", "BattlePod.ini", "BattlePodStandalone/x.dll"];
            string Zip(string name, IEnumerable<string> files)
            {
                string path = Path.Combine(folder, name);
                using var zip = System.IO.Compression.ZipFile.Open(path, System.IO.Compression.ZipArchiveMode.Create);
                foreach (string file in files)
                {
                    using var writer = new StreamWriter(zip.CreateEntry(file, System.IO.Compression.CompressionLevel.NoCompression).Open());
                    if (!file.EndsWith(".bin")) writer.Write("conteudo de " + Path.GetFileName(file));
                }
                return path;
            }
            string Target(string name)
            {
                string path = Directory.CreateDirectory(Path.Combine(folder, name)).FullName;
                File.WriteAllText(Path.Combine(path, "BattlePod.exe"), "nosso");
                return path;
            }
            string[] Files(string path) => [.. Directory.GetFiles(path, "*", SearchOption.AllDirectories).Select(file => Path.GetRelativePath(path, file).Replace('\\', '/')).Order(StringComparer.Ordinal)];
            void Copy(string source, string target, CancellationToken cancel = default)
            {
                using var package = GamePackage.Open(source, target) ?? throw new InvalidDataException("Instalação: jogo não encontrado");
                long done = 0;
                package.CopyTo(target, bytes => done = bytes, cancel);
                Check(done == package.Size && package.Count == game.Length && package.Version == null, "progresso");
            }
            void Fails<T>(string name, string source, string target, CancellationToken cancel = default) where T : Exception
            {
                try { Copy(source, target, cancel); }
                catch (T) { Check(Files(target).SequenceEqual(["BattlePod.exe"]) && Directory.GetDirectories(target).Length == 0, name + ", limpeza"); return; }
                Check(false, name);
            }
            string[] expected = [.. game.Append("BattlePod.exe").Order(StringComparer.Ordinal)];
            void Complete(string name, string target) => Check(Files(target).SequenceEqual(expected) && File.ReadAllText(Path.Combine(target, "BattlePod.exe")) == "nosso" &&
                File.ReadAllText(Path.Combine(target, "Launcher", "Data", "a.txt")) == "conteudo de a.txt", name);

            Check(GamePackage.FreeSpace(folder) is long free && Math.Abs(free - new DriveInfo(folder).AvailableFreeSpace) < 1L << 30, "espaço livre da pasta");
            Check(GamePackage.FreeSpace(Path.Combine(folder, "nao existe")) == null, "espaço livre sem pasta");
            string direct = Target("direto"), nested = Target("dentro"), copy = Target("pasta");
            Copy(Zip("direto.zip", game.Concat(ours)), direct);
            Complete("zip", direct);
            string inside = Zip("dentro.zip", game.Concat(ours).Select(file => "Jogo/1.00/" + file).Append("leia.txt"));
            Copy(inside, nested);
            Complete("zip com pasta", nested);
            System.IO.Compression.ZipFile.ExtractToDirectory(inside, Path.Combine(folder, "extraido"));
            Copy(Path.Combine(folder, "extraido"), copy);
            Complete("pasta", copy);

            string clean = Target("limpa");
            Fails<OperationCanceledException>("cancelar", inside, clean, new CancellationToken(true));
            Fails<InvalidDataException>("caminho para fora da pasta", Zip("fora.zip", game.Append("../fora.txt")), clean);
            Check(!File.Exists(Path.Combine(folder, "fora.txt")), "arquivo fora da pasta");
            string damaged = Zip("danificado.zip", game);
            byte[] bytes = File.ReadAllBytes(damaged);
            bytes[bytes.AsSpan().IndexOf("conteudo de a.txt"u8)] ^= 1;
            File.WriteAllBytes(damaged, bytes);
            Fails<InvalidDataException>("arquivo danificado", damaged, clean);
            Check(GamePackage.Open(Zip("outro.zip", ["a.txt", "Launcher/RSLauncher.exe"]), clean) == null && GamePackage.Open(Path.Combine(folder, "nada"), clean) == null, "sem jogo");
            foreach (string wrong in new[] { Path.Combine(clean, "BattlePod.exe"), direct }) // Não é zip; e o destino dentro da origem
                try { GamePackage.Open(wrong, Path.Combine(direct, "destino"))?.Dispose(); Check(false, wrong); }
                catch (InvalidDataException ex) when (ex.Message == Texts.NotZip || ex.Message == Texts.Inside) { }

            string images = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "BattlePod")).FullName;
            var thread = new Thread(() =>
            {
                for (int i = 0; i < Texts.Languages.Length; i++)
                {
                    Texts.Language = i;
                    void Picture(int number, string source, Func<string> status, bool error = false, double progress = -1, string[]? missing = null) =>
                        InstallWindow.Save(Path.Combine(images, $"instalar-{GameOptions.Language.Values[i]}-{number}.png"), @"C:\Jogos\BattlePod", source, status, error, progress, missing);
                    Picture(1, "", () => "", missing: ["Visual C++ 2010 SP1 x64", "DirectX End-User Runtimes (June 2010)"]);
                    Picture(2, @"D:\Downloads\jogo.zip", () => Texts.Found(GamePackage.Unsupported, 589, 4112000000));
                    Picture(3, @"D:\Downloads\jogo.zip", () => Texts.Copying(42), progress: 0.42);
                    InstallWindow.Save(Path.Combine(images, $"instalar-{GameOptions.Language.Values[i]}-5.png"), @"C:\Jogos\BattlePod", @"D:\Downloads\jogo.zip", () => "", finished: true);
                    Picture(4, @"D:\Downloads", () => Texts.NotFound, error: true);
                }
                Texts.Language = 0;
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
        }
        finally { Directory.Delete(folder, true); }
    }

    static void ControlSettings()
    {
        string folder = Directory.CreateTempSubdirectory("BattlePod").FullName;
        try
        {
            static PromptInput Press(int button) => new(Pressed: PadButtons.Bit(button));
            void Check(bool ok, string name) { if (!ok) throw new InvalidDataException("Controles: " + name); }
            string Buttons(MenuState state) => string.Join(" ", state.Items.Select(item => item.Selected));
            var page = new ControlsPage(folder);
            var state = new MenuState(page.Page);
            void Step(params PromptInput[] steps) { foreach (var step in steps) { state.Update(default); state.Update(step); } }
            Check(Buttons(state) == "0 7 0 12 8 9 1 0 0", "padrão");
            var confirm = new PromptInput(Confirm: true, Pressed: PadButtons.Bit(0));
            for (int i = 0; i < 8; i++) Step(new PromptInput(Up: true));    // Do botão de iniciar até a primeira linha
            state.Update(default); state.Update(confirm); state.Update(confirm);
            Check(state.Capture == 1, "A que abriu a troca não é escolhido");
            Step(new PromptInput(Cancel: true, Pressed: PadButtons.Bit(1)));  // B é escolhido, não fecha o menu
            Check(state.Capture == -1 && Buttons(state) == "0 1 0 12 8 9 1 0 0", "novo botão");
            Step(confirm, Press(0));
            Check(Buttons(state) == "0 0 1 12 8 9 1 0 0", "botão repetido troca as ações");
            Step(confirm, new PromptInput(Cancel: true, Escape: true));
            Check(state.Capture == -1 && Buttons(state) == "0 0 1 12 8 9 1 0 0", "Esc cancela");
            Step(confirm);
            for (int i = 0; i < 250; i++) state.Update(default);
            Check(state.Capture == -1, "desiste sozinho");
            state.Activate(6); state.Activate(7);
            Settings.Save(folder, page.Values);
            Check(Buttons(new MenuState(new ControlsPage(folder).Page)) == "0 0 1 12 8 9 0 1 0" && Settings.Load(folder, "ButtonFire") == "A", "BattlePod.ini");
            state.Activate(8);
            Check(Buttons(state) == "0 7 0 12 8 9 1 0 0", "restaurar");
            File.WriteAllText(Path.Combine(folder, "BattlePod.ini"), "[BattlePod]\r\nButtonFire=xyz\r\nButtonSecondary=l3\r\nButtonCoin=LT\r\n");
            var bindings = Bindings.Load(folder);
            Check(bindings == Bindings.Standard with { Secondary = 0x40, Coin = 0x10000 }, "nomes no arquivo");
            var pressed = Controls.Map(new Pad { Buttons = 0x40, RT = 255, LT = 255 }, true, false, bindings);
            Check(pressed is { SystemButtons: 0, Weapons: 3, Coin: true }, "botão do operador reaproveitado");
            Check(Controls.Map(new Pad { Buttons = 0x10F7, RT = 255 }, true, false) is { SystemButtons: 128, Main: 240, View: 128, Weapons: 3, Coin: true }, "botões originais");
            Check(Controls.Map(new Pad { Buttons = 0x10F7, RT = 255 }, true, false, operatorMenu: false) is { SystemButtons: 0, Main: 240, View: 128, Weapons: 3, Coin: true }, "menu do gabinete bloqueado");
            Check(!Controller.OperatorMenu(folder), "menu do gabinete desligado por padrão");
            Settings.Save(folder, ("OperatorMenu", "on"));
            Check(Controller.OperatorMenu(folder), "menu do gabinete ligado");
        }
        finally { Texts.CoinButton = "Back"; Directory.Delete(folder, true); }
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
        // Uma ficha: conta uma vez com o botão segurado, e o jogo a desconta depois.
        simulate(Controls.Map(new Pad { Buttons = 0x20 }, true, false));
        const string oneCoin = "E0001A0101000000000100010000018000800080008000800080000120";
        Exchange(poll, oneCoin, 1);
        Exchange(poll, oneCoin, 1);
        simulate(Controls.Map(default, true, false));
        Exchange("E001053001000138", "E00003010105", 1);
        Exchange(poll, neutral, 1);
        Exchange("E0FF03F0D9CBE001021114", "E0000401013137", 0);
    }
}

// Aparelhos virtuais do SDL, usados só aqui.
static partial class Sdl
{
    [StructLayout(LayoutKind.Sequential)]
    struct Description
    {
        public uint Version;
        public ushort Type, Padding, Vendor, Product, Axes, Buttons, Balls, Hats, Touchpads, Sensors, Padding2, Padding3;
        public uint ButtonMask, AxisMask;
        public IntPtr Name, TouchpadList, SensorList, UserData, Update, SetPlayerIndex, Rumble, RumbleTriggers, SetLed, SendEffect, SetSensorsEnabled, Cleanup;
    }

    [DllImport("SDL3")] static extern uint SDL_AttachVirtualJoystick(in Description description);
    [DllImport("SDL3")][return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_DetachVirtualJoystick(uint id);
    [DllImport("SDL3")][return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_SetJoystickVirtualAxis(IntPtr joystick, int axis, short value);
    [DllImport("SDL3")][return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_SetJoystickVirtualButton(IntPtr joystick, int button, [MarshalAs(UnmanagedType.I1)] bool down);
    [DllImport("SDL3")][return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_SetJoystickVirtualHat(IntPtr joystick, int hat, byte value);

    public static uint Attach(string name, int type, int axes, int buttons, int hats)
    {
        IntPtr text = Marshal.StringToCoTaskMemUTF8(name);
        try
        {
            return SDL_AttachVirtualJoystick(new Description { Version = (uint)Marshal.SizeOf<Description>(), Type = (ushort)type, Name = text,
                Axes = (ushort)axes, Buttons = (ushort)buttons, Hats = (ushort)hats });
        }
        finally { Marshal.FreeCoTaskMem(text); }
    }
}