using System.Diagnostics;
using System.Runtime.InteropServices;

static class App
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int MessageBoxW(IntPtr owner, string text, string caption, uint type);

    static int Main(string[] args)
    {
        if (args is ["--child"]) return 7; // Alvo inofensivo do autoteste
        if (args is ["--close"]) return ExitControl.RequestClose() ? 0 : 2;
        System.Windows.Forms.Application.SetHighDpiMode(System.Windows.Forms.HighDpiMode.PerMonitorV2);
        bool quiet = args.Contains("--quiet");
        TextWriter log = Console.Out;
        string? session = null;
        StartMenu? menu = null;
        string? choice = null;
        try
        {
            string root = Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory); // O jogo fica na pasta do BattlePod.exe
            string bin = Path.Combine(root, "BattlePodStandalone", "ClientIO", "bin");
            string own = Path.Combine(root, "BattlePodStandalone", "GameDll", "bin", "BattlePodGame.dll");
            string core = args.Contains("--openparrot") ? Path.Combine(bin, "OpenParrot64.dll") : own;
            string io = Path.Combine(bin, "BattlePodIO.dll");
            string game = Path.Combine(root, "Launcher", "RSLauncher.exe");
            foreach (string file in new[] { core, io })
                if (!File.Exists(file)) throw new FileNotFoundException("Arquivo não encontrado: " + file);
            var library = NativeLibrary.Load(io);
            NativeLibrary.SetDllImportResolver(typeof(App).Assembly,
                (name, _, _) => name == "BattlePodIO.dll" ? library : name == "SDL3" && NativeLibrary.TryLoad(Path.Combine(bin, "SDL3.dll"), out var sdl) ? sdl : IntPtr.Zero);

            Environment.SetEnvironmentVariable("PATH", bin + ";" + Environment.GetEnvironmentVariable("PATH"));
            if (args.Contains("--test")) { SelfTest.Run(io, own); return 0; }

            Texts.Language = GameOptions.Current(root, GameOptions.Language);
            foreach (string name in new[] { "RSLauncher", "BattlePodLauncher", "SWArcGame-Win64-Shipping", "OpenParrotLoader64", "TeknoParrotUi" })
                if (Process.GetProcessesByName(name).Length != 0)
                    throw new InvalidOperationException(Texts.CloseFirst(name));
            if (!File.Exists(game))
            {
                bool open = InstallWindow.Ask(root);
                if (File.Exists(game)) Settings.Save(root, (GameOptions.Language.Key, GameOptions.Language.Values[Texts.Language]));
                if (!open) return 0;
            }

            var controller = new Controller(root);
            var screen = System.Windows.Forms.Screen.PrimaryScreen!.Bounds.Size;
            string? savedSize = Settings.Load(root, "Resolution");
            var aspects = Resolution.Aspects(screen);
            int aspect = Resolution.Aspect(aspects, savedSize);
            var sizes = Resolution.List(screen, aspects[aspect]);
            int size = Resolution.Pick(sizes, savedSize);
            int mode = Array.IndexOf(Resolution.Modes, Settings.Load(root, "Mode"));
            if (mode < 0) mode = Array.IndexOf(Resolution.Modes, "borderless"); // Padrão
            if (!args.Contains("--play")) // --play abre o jogo direto, sem o menu
            {
                string gameExe = Path.Combine(root, "Binaries", "Win64", "SWArcGame-Win64-Shipping.exe");
                var gpus = Graphics.List();
                string[] names = [.. gpus.Select(gpu => gpu.Name)];
                int saved = Graphics.Load(gameExe); // Sem escolha anterior, sugere a de alto desempenho
                MenuItem Item(Func<string> title, MenuKind kind, GameOption option, Action<int>? changed = null) => new(title, kind, option.Names, GameOptions.Current(root, option), changed);
                var gpu = new MenuItem(() => Texts.Gpu, MenuKind.List, () => names, Math.Max(0, gpus.FindIndex(gpu => gpu.Preference == saved)));
                var resolution = new MenuItem(() => Texts.Resolution, MenuKind.List, () => sizes, size);
                var proportion = new MenuItem(() => Texts.Aspect, MenuKind.Radio, () => aspects, aspect, index =>
                {
                    sizes = Resolution.List(screen, aspects[index]); // A lista de resoluções acompanha a proporção
                    resolution.Select(Resolution.Pick(sizes, savedSize));
                });
                var screenMode = new MenuItem(() => Texts.Screen, MenuKind.Radio, () => Texts.Modes, mode);
                var difficulty = Item(() => Texts.Difficulty, MenuKind.List, GameOptions.Difficulty);
                var volume = Item(() => Texts.Volume, MenuKind.Slider, GameOptions.Volume);
                var demo = Item(() => Texts.DemoVolume, MenuKind.Slider, GameOptions.DemoVolume);
                var freePlay = Item(() => Texts.FreePlay, MenuKind.Switch, GameOptions.FreePlay);
                var operatorMenu = new MenuItem(() => Texts.OperatorMenu, MenuKind.Switch, () => Texts.OnOff, Controller.OperatorMenu(root) ? 0 : 1);
                var language = Item(() => Texts.LanguageTitle, MenuKind.List, GameOptions.Language, index => Texts.Language = index);
                using var controls = new ControlsPage(root); // Solta o HOTAS antes de o jogo começar a usá-lo
                menu = StartMenu.Ask(() => { controller.Read(); return ExitControl.ReadInput(0x1B, controller.Slot); },
                    new(() => Texts.General, language), new(() => Texts.Game, difficulty, volume, demo, freePlay, operatorMenu), controls.Page, new(() => Texts.Graphics, gpu, proportion, resolution, screenMode));
                if (menu == null) return 0;
                if (gpus.Count > 1)
                {
                    Graphics.Save(gameExe, gpus[gpu.Selected].Preference);
                    choice = "Placa escolhida: " + gpus[gpu.Selected].Name;
                }
                size = resolution.Selected;
                mode = screenMode.Selected;
                Settings.Save(root, [.. controls.Values, ("Resolution", sizes[size]), ("Mode", Resolution.Modes[mode]),
                    (GameOptions.Difficulty.Key, GameOptions.Difficulty.Values[difficulty.Selected]),
                    (GameOptions.Volume.Key, GameOptions.Volume.Values[volume.Selected]),
                    (GameOptions.DemoVolume.Key, GameOptions.DemoVolume.Values[demo.Selected]),
                    (GameOptions.FreePlay.Key, GameOptions.FreePlay.Values[freePlay.Selected]),
                    ("OperatorMenu", operatorMenu.Selected == 0 ? "on" : "off"),
                    (GameOptions.Language.Key, GameOptions.Language.Values[language.Selected])]);
                controller.Configure(root);
            }

            InstallWindow.Finish(); // Com --play não há menu para fechá-la

            // O Gerenciador de Tarefas mostra o nome do arquivo: abre uma cópia idêntica com o nosso nome.
            if (core == own) game = NamedCopy(game, "BattlePodLauncher.exe");

            session = Path.Combine(root, "BattlePodStandalone", "App", "logs", DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
            Directory.CreateDirectory(session);
            log = TextWriter.Synchronized(new StreamWriter(Path.Combine(session, "launcher.log")) { AutoFlush = true });
            using var jvsLog = new StreamWriter(Path.Combine(session, "jvs.log")) { AutoFlush = true };

            // O RSLauncher e o jogo herdam este ambiente.
            foreach (string name in new[] { "TP_REMOTETHREAD", "TP_POSTSTART_REMOTETHREAD_MS", "TP_ENTRYPOINT_REMOTETHREAD_MS",
                                            "TP_LOADER_MANAGED_INIT", "TP_PRELOAD_DLL", "TP_DIRECTHOOK" })
                Environment.SetEnvironmentVariable(name, null);
            // O registro só tem este ajuste para RSLauncher.exe. Sem ele o Windows amplia e borra o jogo.
            Environment.SetEnvironmentVariable("__COMPAT_LAYER", "HighDpiAware");
            Environment.SetEnvironmentVariable("TP_GAME_WORKING_DIRECTORY", Path.GetDirectoryName(game));
            Environment.SetEnvironmentVariable("BATTLEPOD_SERIAL_LOG", Path.Combine(session, "client.log"));

            Environment.SetEnvironmentVariable("BATTLEPOD_MODE", Resolution.Modes[mode]);
            var (window, render) = Resolution.Apply(Resolution.Modes[mode], sizes[size], screen);
            Environment.SetEnvironmentVariable("BATTLEPOD_WINDOW", window);
            Environment.SetEnvironmentVariable("BATTLEPOD_RENDER", render);
            GameOptions.Apply(root);
            bool camera = Settings.Camera(root);
            Environment.SetEnvironmentVariable("BATTLEPOD_CAMERA", camera ? "1" : null); // Sem ela, a DLL bloqueia a câmera
            int exitKey = ExitControl.ReadKey(root);
            Environment.SetEnvironmentVariable("BATTLEPOD_EXIT_KEY", exitKey.ToString()); // A DLL esconde esta tecla do jogo

            using var hotas = HotasSettings.Enabled(root) ? new Hotas(root, message => Write(log, message)) : null;
            controller.Hotas = hotas;
            bool paid = Settings.Load(root, "FreePlay") == "off"; // Com Free Play, a ficha não faz nada
            using var server = new JvsServer("", jvsLog, () =>
            {
                var current = controller.Read();
                current = ExitControl.InputBlocked ? Controls.Map(default, false, false)
                    : current with { Coin = paid && (current.Coin || ExitControl.CoinKey(root)) };
                return (current, controller.Slot);
            });
            var serving = Task.Run(() => server.Run(TimeSpan.FromSeconds(60)));
            Write(log, "BattlePod " + Theme.Version);
            if (choice != null) Write(log, choice);
            Write(log, $"Resolução: {sizes[size]}, tela: {Resolution.Modes[mode]}");
            Write(log, "Opções do jogo: " + string.Join(", ", GameOptions.All.Select(option => $"{option.Key}={Settings.Load(root, option.Key) ?? "padrão"}")));
            Write(log, "Controle: " + string.Join(", ", Bindings.Keys.Select((key, action) => $"{key}={PadButtons.Names[Bindings.Index(root, action)]}")) +
                $", ReverseY={(Controller.ReverseY(root) ? "on" : "off")}, ReverseThrottle={(Controller.ReverseThrottle(root) ? "on" : "off")}, OperatorMenu={(Controller.OperatorMenu(root) ? "on" : "off")}");
            Write(log, "Câmera: " + (camera ? "liberada" : "bloqueada"));
            Write(log, $"Servidor JVS pronto. PID {Environment.ProcessId}");

            using var process = GameProcess.Start(game, "", core, message => Write(log, message));
            Write(log, $"RSLauncher iniciado. PID {process.Id}");
            ExitControl.Wait(process, root, exitKey,
                () => controller.Slot, message => Write(log, message));
            Write(log, $"RSLauncher encerrado: {process.HasExited}");
            server.Stop(); serving.Wait(5000);
            if (serving.IsCompletedSuccessfully && serving.Result is string failure)
                throw new IOException("Comunicação JVS: " + failure);
            Write(log, "Fim normal");
            return 0;
        }
        catch (Exception ex)
        {
            if (ex is AggregateException { InnerException: { } inner }) ex = inner;
            Write(log, "ERRO " + ex);
            menu?.Finish();
            if (!quiet && !args.Contains("--test"))
                MessageBoxW(IntPtr.Zero, ex.Message + (session == null ? "" : "\n\nLog: " + session), "Battle Pod", 0x10);
            return 1;
        }
        finally { menu?.Finish(); log.Flush(); }
    }

    static void Write(TextWriter log, string text) => log.WriteLine($"{DateTime.Now:HH:mm:ss.fff} {text}");

    static string NamedCopy(string original, string name)
    {
        string copy = Path.Combine(Path.GetDirectoryName(original)!, name);
        if (!File.Exists(copy) || !File.ReadAllBytes(copy).AsSpan().SequenceEqual(File.ReadAllBytes(original)))
            File.Copy(original, copy, overwrite: true);
        return copy;
    }
}
