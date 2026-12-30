using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

// HOTAS e joysticks, lidos pelo SDL3. Experimental: só é usado com Controller=hotas no BattlePod.ini.
static partial class Sdl
{
    public const uint Joystick = 0x200;
    public const int Gamepad = 1, FlightStick = 4, Throttle = 9;

    [DllImport("SDL3")][return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_SetHint([MarshalAs(UnmanagedType.LPUTF8Str)] string name, [MarshalAs(UnmanagedType.LPUTF8Str)] string value);
    [DllImport("SDL3")][return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_Init(uint flags);
    [DllImport("SDL3")] public static extern void SDL_Quit();
    [DllImport("SDL3")] static extern IntPtr SDL_GetError();
    [DllImport("SDL3")] static extern void SDL_free(IntPtr memory);
    [DllImport("SDL3")] static extern IntPtr SDL_GetJoysticks(out int count);
    [DllImport("SDL3")] static extern IntPtr SDL_GetJoystickNameForID(uint id);
    [DllImport("SDL3")] public static extern int SDL_GetJoystickTypeForID(uint id);
    [DllImport("SDL3")] public static extern IntPtr SDL_OpenJoystick(uint id);
    [DllImport("SDL3")] public static extern void SDL_CloseJoystick(IntPtr joystick);
    [DllImport("SDL3")][return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_JoystickConnected(IntPtr joystick);
    [DllImport("SDL3")] public static extern int SDL_GetNumJoystickAxes(IntPtr joystick);
    [DllImport("SDL3")] public static extern int SDL_GetNumJoystickButtons(IntPtr joystick);
    [DllImport("SDL3")] public static extern int SDL_GetNumJoystickHats(IntPtr joystick);
    [DllImport("SDL3")] public static extern void SDL_SetJoystickEventsEnabled([MarshalAs(UnmanagedType.I1)] bool enabled);
    [DllImport("SDL3")] public static extern void SDL_UpdateJoysticks();
    [DllImport("SDL3")] public static extern short SDL_GetJoystickAxis(IntPtr joystick, int axis);
    [DllImport("SDL3")][return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_GetJoystickButton(IntPtr joystick, int button);
    [DllImport("SDL3")] public static extern byte SDL_GetJoystickHat(IntPtr joystick, int hat);

    public static string Error => Marshal.PtrToStringUTF8(SDL_GetError()) ?? "";
    public static string Name(uint id) => Marshal.PtrToStringUTF8(SDL_GetJoystickNameForID(id)) ?? "";
    public static uint[] Ids()
    {
        IntPtr list = SDL_GetJoysticks(out int count);
        if (list == IntPtr.Zero) return [];
        var ids = new int[count];
        Marshal.Copy(list, ids, 0, count);
        SDL_free(list);
        return [.. ids.Select(id => (uint)id)];
    }
}

// Um comando do BattlePod.ini: axis3, -axis3, button1 ou hat1left; depois de @, parte do nome do aparelho. Os números começam em 1.
readonly record struct HotasInput(string Kind, int Number, bool Inverted = false, int Direction = 0, string? Device = null)
{
    static readonly string[] directions = ["up", "right", "down", "left"]; // Bits 1, 2, 4 e 8 do SDL

    public override string ToString() => (Inverted ? "-" : "") + Kind + Number + (Direction == 0 ? "" : directions[System.Numerics.BitOperations.Log2((uint)Direction)]) + (string.IsNullOrWhiteSpace(Device) ? "" : "@" + Device);

    // null se o texto não for um comando.
    public static HotasInput? Parse(string? text)
    {
        var match = Regex.Match(text ?? "", @"^\s*(?:(?<inverted>-?)(?<kind>axis)|(?<kind>button)|(?<kind>hat))(?<number>[1-9]\d{0,2})(?<direction>up|right|down|left)?\s*(?:@\s*(?<device>.*\S))?\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (!match.Success) return null;
        string kind = match.Groups["kind"].Value.ToLowerInvariant();
        int direction = Array.IndexOf(directions, match.Groups["direction"].Value.ToLowerInvariant());
        if (kind == "hat" != direction >= 0) return null;
        return new(kind, int.Parse(match.Groups["number"].Value), match.Groups["inverted"].Value == "-", direction < 0 ? 0 : 1 << direction,
            match.Groups["device"].Success ? match.Groups["device"].Value : null);
    }
}

// Comandos na ordem de Keys; null usa a escolha automática.
sealed record HotasSettings(HotasInput?[] Inputs, int DeadZone)
{
    public static readonly string[] Keys = ["HotasX", "HotasY", "HotasThrottle", "HotasFire", "HotasSecondary", "HotasView", "HotasStart", "HotasCoin"];
    public const int Axes = 3; // Os três primeiros
    public const string Automatic = "auto";
    // Sentido de cada eixo no SDL: direita é positivo, para a frente é negativo.
    public static readonly int[] Signs = [1, -1, -1];

    public static bool Enabled(string root) => string.Equals(Settings.Load(root, "Controller"), "hotas", StringComparison.OrdinalIgnoreCase);

    public static HotasSettings Load(string root, Action<string> log)
    {
        var inputs = new HotasInput?[Keys.Length];
        for (int i = 0; i < Keys.Length; i++)
        {
            string? text = Settings.Load(root, Keys[i]);
            if (string.IsNullOrWhiteSpace(text) || text.Equals(Automatic, StringComparison.OrdinalIgnoreCase)) continue;
            inputs[i] = HotasInput.Parse(text);
            if (inputs[i] is { } input && (input.Kind == "axis") != (i < Axes)) inputs[i] = null;
            if (inputs[i] == null) log($"HOTAS: {Keys[i]}={text} não é válido; usando a escolha automática");
        }
        int percent = int.TryParse(Settings.Load(root, "HotasDeadzone"), out int value) ? Math.Clamp(value, 0, 50) : 3;
        return new(inputs, 32767 * percent / 100);
    }
}

// Leitura já no sentido do jogo: para cima e para a frente são positivos. Eixo null: não há aparelho para ele.
sealed record HotasState(int? X, int? Y, int? Throttle, bool Fire, bool Secondary, bool View, bool Start, bool Coin)
{
    public static readonly HotasState Empty = new(null, null, null, false, false, false, false, false);
}

// Pedido do menu: o próximo eixo movido (Inverted: para o lado negativo) ou botão apertado.
sealed class HotasCapture(bool axis)
{
    volatile object? found;
    public bool Axis => axis;
    public HotasInput? Found { get => (HotasInput?)found; set => found = value; }
    public HashSet<HotasInput>? Held;
    public readonly Dictionary<(uint, int), (int Low, int High, int Last, long Since)> Moves = [];
}

// Abre e lê os aparelhos. Tudo na mesma thread, a que criou o objeto.
sealed class HotasReader : IDisposable
{
    sealed record Device(uint Id, IntPtr Handle, string Name, int Type, int Axes, int Buttons, int Hats, short[] Rest)
    {
        public bool Has(string text) => Name.Contains(text, StringComparison.OrdinalIgnoreCase);
        public bool IsThrottle => Type == Sdl.Throttle || Has("throttle");
        public bool IsStick => Axes >= 2 && !IsThrottle && !Has("pedal") && !Has("rudder");
    }

    readonly HotasSettings settings;
    readonly Action<string> log;
    readonly List<Device> devices = [];
    readonly HashSet<HotasInput> seen = [];
    readonly HashSet<uint> ignored = [];
    HotasInput?[] defaults = new HotasInput?[HotasSettings.Keys.Length];
    long listAt;
    bool separate; // Já houve um acelerador separado: se ele sair, nenhum eixo do manche toma o lugar

    // simulated: só aparelhos virtuais, para o autoteste não depender do que está ligado no computador.
    public HotasReader(HotasSettings settings, Action<string> log, bool simulated = false)
    {
        this.settings = settings;
        this.log = log;
        Sdl.SDL_SetHint("SDL_NO_SIGNAL_HANDLERS", "1");
        Sdl.SDL_SetHint("SDL_JOYSTICK_ALLOW_BACKGROUND_EVENTS", "1"); // A janela em foco é a do jogo
        Sdl.SDL_SetHint("SDL_JOYSTICK_THREAD", "1");                   // Avisos de conexão sem precisar de janela nossa
        Sdl.SDL_SetHint("SDL_JOYSTICK_HIDAPI", "0");
        foreach (string source in new[] { "SDL_JOYSTICK_DIRECTINPUT", "SDL_XINPUT_ENABLED" }) Sdl.SDL_SetHint(source, simulated ? "0" : "1");
        if (!Sdl.SDL_Init(Sdl.Joystick)) throw new InvalidOperationException("SDL: " + Sdl.Error);
        Sdl.SDL_SetJoystickEventsEnabled(false); // Lemos o estado; a fila de eventos cresceria sem uso
    }

    public string[] Names => [.. devices.Select(device => device.Name)];

    void Refresh()
    {
        foreach (var gone in devices.Where(device => !Sdl.SDL_JoystickConnected(device.Handle)).ToArray())
        {
            log("HOTAS: desconectado: " + gone.Name);
            Sdl.SDL_CloseJoystick(gone.Handle);
            devices.Remove(gone);
        }
        foreach (uint id in Sdl.Ids())
        {
            if (ignored.Contains(id) || devices.Exists(device => device.Id == id)) continue;
            string name = Sdl.Name(id);
            int type = Sdl.SDL_GetJoystickTypeForID(id);
            // Controles tipo Xbox já são lidos por outro caminho; só entram aqui se o arquivo citar o nome.
            bool named = settings.Inputs.Any(input => input?.Device is string text && name.Contains(text, StringComparison.OrdinalIgnoreCase));
            IntPtr handle = type == Sdl.Gamepad && !named ? IntPtr.Zero : Sdl.SDL_OpenJoystick(id);
            if (handle == IntPtr.Zero)
            {
                ignored.Add(id);
                log($"HOTAS: ignorado: {name}{(type == Sdl.Gamepad && !named ? " (controle comum)" : ", " + Sdl.Error)}");
                continue;
            }
            int axes = Math.Max(0, Sdl.SDL_GetNumJoystickAxes(handle)), buttons = Math.Max(0, Sdl.SDL_GetNumJoystickButtons(handle)), hats = Math.Max(0, Sdl.SDL_GetNumJoystickHats(handle));
            if (axes + buttons + hats == 0) // Canal interno do fabricante: alguns controles de Xbox têm
            {
                Sdl.SDL_CloseJoystick(handle);
                ignored.Add(id);
                log($"HOTAS: ignorado: {name} (sem eixos nem botões)");
                continue;
            }
            devices.Add(new(id, handle, name, type, axes, buttons, hats,
                [.. Enumerable.Range(0, axes).Select(axis => Sdl.SDL_GetJoystickAxis(handle, axis))]));
            log($"HOTAS: conectado: {name}, {devices[^1].Axes} eixos, {devices[^1].Buttons} botões, {devices[^1].Hats} direcionais");
        }
    }

    Device? Find(string name) => devices.Find(item => item.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) ?? devices.Find(item => item.Has(name));
    Device? Stick => devices.Find(device => device.IsStick && device.Type == Sdl.FlightStick) ?? devices.Find(device => device.IsStick);
    Device? Lever => devices.Find(device => device.IsThrottle && device.Axes > 0);

    // Escolha automática de cada comando, pelo manche e pelo acelerador reconhecidos.
    public HotasInput?[] Defaults()
    {
        Device? stick = Stick, lever = Lever;
        var defaults = new HotasInput?[HotasSettings.Keys.Length];
        if (stick != null)
            for (int i = 0; i < defaults.Length; i++)
                defaults[i] = i < HotasSettings.Axes ? new("axis", i + 1, Device: stick.Name) : new("button", i - HotasSettings.Axes + 1, Device: stick.Name);
        // Em aparelho único, a alavanca costuma ser o último eixo; em acelerador separado, o terceiro.
        defaults[2] = lever != null ? new("axis", Math.Min(3, lever.Axes), Device: lever.Name)
            : !separate && stick is { Axes: > 2 } ? new("axis", stick.Axes, Device: stick.Name) : null;
        return defaults;
    }

    public HotasState Poll()
    {
        Sdl.SDL_UpdateJoysticks();
        if (Environment.TickCount64 >= listAt || devices.Exists(device => !Sdl.SDL_JoystickConnected(device.Handle)))
        {
            listAt = Environment.TickCount64 + 500;
            Refresh();
            separate |= Lever != null;
            defaults = Defaults();
        }
        LogUse();

        // Sem nome no comando, vale o manche; no acelerador, o aparelho separado, se houver.
        (HotasInput, Device)? Resolve(int key) => (settings.Inputs[key] ?? defaults[key]) is { } input
            && (input.Device is string name ? Find(name) : key == 2 && separate ? Lever : Stick) is { } device ? (input, device) : null;
        int? Axis(int key) => Resolve(key) is var (input, device) && input.Number <= device.Axes
            ? Sdl.SDL_GetJoystickAxis(device.Handle, input.Number - 1) * (input.Inverted ? -HotasSettings.Signs[key] : HotasSettings.Signs[key]) : null;
        bool Button(int key) => Resolve(key) is var (input, device) && (input.Kind == "hat"
            ? input.Number <= device.Hats && (Sdl.SDL_GetJoystickHat(device.Handle, input.Number - 1) & input.Direction) != 0
            : input.Number <= device.Buttons && Sdl.SDL_GetJoystickButton(device.Handle, input.Number - 1));
        return new(Axis(0), Axis(1), Axis(2), Button(3), Button(4), Button(5), Button(6), Button(7));
    }

    static IEnumerable<HotasInput> Pressed(Device device)
    {
        for (int i = 0; i < device.Buttons; i++)
            if (Sdl.SDL_GetJoystickButton(device.Handle, i)) yield return new("button", i + 1, Device: device.Name);
        for (int i = 0; i < device.Hats; i++)
        {
            int hat = Sdl.SDL_GetJoystickHat(device.Handle, i);
            for (int bit = 1; bit <= 8; bit <<= 1) if ((hat & bit) != 0) yield return new("hat", i + 1, false, bit, device.Name);
        }
    }

    // Anota a primeira vez que cada comando é usado: ajuda a entender um relato de problema.
    void LogUse()
    {
        foreach (var device in devices)
        {
            void Used(HotasInput input) { if (seen.Add(input)) log("HOTAS: usado: " + input); }
            for (int i = 0; i < device.Axes; i++)
                if (Math.Abs(Sdl.SDL_GetJoystickAxis(device.Handle, i) - device.Rest[i]) > 12000) Used(new("axis", i + 1, Device: device.Name));
            foreach (var input in Pressed(device)) Used(input);
        }
    }

    // Procura o comando pedido pelo menu; chamado a cada leitura até achar.
    public void Detect(HotasCapture capture)
    {
        if (capture.Found != null) return;
        long now = Environment.TickCount64;
        if (!capture.Axis)
        {
            var pressed = devices.SelectMany(Pressed).ToHashSet();
            capture.Held ??= [.. pressed]; // O que já estava apertado não conta até ser solto
            capture.Held.IntersectWith(pressed);
            pressed.ExceptWith(capture.Held);
            if (pressed.Count > 0) capture.Found = pressed.First();
            return;
        }
        // Precisa ter andado bastante e parar perto do fim: voltar ao centro ou recuar a alavanca antes não conta.
        foreach (var device in devices)
            for (int i = 0; i < device.Axes; i++)
            {
                int value = Sdl.SDL_GetJoystickAxis(device.Handle, i);
                var (low, high, last, since) = capture.Moves.TryGetValue((device.Id, i), out var known) ? known : (value, value, value, now);
                if (Math.Abs(value - last) > 1500) (last, since) = (value, now);
                capture.Moves[(device.Id, i)] = (low, high, last, since) = (Math.Min(low, value), Math.Max(high, value), last, since);
                if (high - low > 16000 && Math.Abs(value) > 20000 && now - since >= 400)
                {
                    capture.Found = new("axis", i + 1, value < 0, Device: device.Name);
                    return;
                }
            }
    }
    public void Dispose()
    {
        foreach (var device in devices) Sdl.SDL_CloseJoystick(device.Handle);
        devices.Clear();
        Sdl.SDL_Quit();
    }
}

// Mantém a leitura em uma thread própria. Qualquer falha só desliga o HOTAS; o controle de Xbox continua.
sealed class Hotas : IDisposable
{
    readonly Thread thread;
    volatile HotasState state = HotasState.Empty;
    volatile bool stop;
    volatile string[] names = [];
    volatile HotasInput?[] defaults = new HotasInput?[HotasSettings.Keys.Length];
    volatile HotasCapture? capture;

    public int DeadZone { get; }
    public HotasState State => state;
    public string[] Names => names;
    public HotasInput?[] Defaults => defaults;
    public HotasCapture Capture(bool axis) => capture = new(axis);

    public Hotas(string root, Action<string> log, bool simulated = false)
    {
        var settings = HotasSettings.Load(root, log);
        DeadZone = settings.DeadZone;
        thread = new Thread(() =>
        {
            try
            {
                using var reader = new HotasReader(settings, log, simulated);
                while (!stop)
                {
                    state = reader.Poll();
                    if (!names.SequenceEqual(reader.Names)) { defaults = reader.Defaults(); names = reader.Names; }
                    if (capture is { } wanted) reader.Detect(wanted);
                    Thread.Sleep(4);
                }
            }
            catch (Exception ex) { log("HOTAS desligado: " + ex.Message); }
            finally { state = HotasState.Empty; }
        }) { IsBackground = true, Name = "HOTAS" };
        thread.Start();
    }

    public void Dispose() { stop = true; thread.Join(2000); }
}