using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;

// O jogo de arcade não tem opção de pausar nem de sair. A tecla ExitKey (Esc) pausa e abre uma pergunta;
// "BattlePod.exe --close" fecha sem perguntar.
static class ExitControl
{
    const string GameName = "SWArcGame-Win64-Shipping";
    const string CloseEvent = "BattlePod-Close";
    const string PauseEvent = "BattlePod-Pause"; // Ligado: a BattlePodGame.dll mantém o jogo pausado

    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out int process);
    [DllImport("xinput1_4.dll")] static extern uint XInputGetState(uint index, out Pad pad);

    static volatile bool inputBlocked;
    // Durante a pergunta o servidor JVS envia comandos neutros ao jogo.
    public static bool InputBlocked => inputBlocked;

    public static bool RequestClose()
    {
        if (!EventWaitHandle.TryOpenExisting(CloseEvent, out var signal)) return false;
        using (signal) return signal.Set();
    }

    // ExitKey é opcional no BattlePod.ini: código da tecla em hexadecimal, como 0x1B (Esc).
    public static int ReadKey(string root) =>
        Settings.Load(root, "ExitKey") is string text && text.StartsWith("0x", StringComparison.OrdinalIgnoreCase) &&
        int.TryParse(text.AsSpan(2), NumberStyles.HexNumber, null, out int key) && key is > 0 and < 256 ? key : 0x1B;

    // Tecla 5: ficha, só com o jogo em foco.
    public static bool CoinKey(string gameRoot)
    {
        if (!Down(0x35)) return false;
        GetWindowThreadProcessId(GetForegroundWindow(), out int id);
        return Games(gameRoot).Any(game => game.Id == id);
    }

    // Retorna quando o RSLauncher termina. gameRoot limita quais processos podem ser fechados.
    public static void Wait(Process launcher, string gameRoot, int key, Func<int> slot, Action<string> log)
    {
        using var signal = new EventWaitHandle(false, EventResetMode.AutoReset, CloseEvent);
        using var pause = new EventWaitHandle(false, EventResetMode.ManualReset, PauseEvent);
        string? reason = null;
        bool wasDown = true; // Exige soltar a tecla antes de cada pergunta
        while (reason == null && !launcher.WaitForExit(30))
        {
            if (signal.WaitOne(0)) { reason = "comando --close"; break; }
            bool down = Down(key);
            if (down && !wasDown)
            {
                if (!GameFocused(launcher, gameRoot)) continue; // Confere de novo enquanto a tecla estiver apertada
                log("Jogo pausado");
                bool closeSignal = false, lostFocus = false;
                inputBlocked = true;
                pause.Set();
                try
                {
                    bool leave;
                    string answer;
                    do
                    {
                        // Em outro programa a janela some, mas o jogo continua pausado até o usuário voltar.
                        while (lostFocus && !launcher.HasExited && !GameFocused(launcher, gameRoot) && !closeSignal)
                            closeSignal = signal.WaitOne(100);
                        lostFocus = false;
                        if (closeSignal) { (leave, answer) = (true, "--close"); break; }
                        (leave, answer) = ExitPrompt.Ask(GetForegroundWindow(), () => ReadInput(key, slot()), () =>
                        {
                            if (signal.WaitOne(0)) { closeSignal = true; return true; }
                            if (launcher.HasExited) return false;
                            if (!GameFocused(launcher, gameRoot)) { lostFocus = true; return false; }
                            return null;
                        });
                    } while (lostFocus && !launcher.HasExited);
                    if (leave) reason = closeSignal ? "comando --close" : $"confirmado na pergunta ({answer})";
                    else
                    {
                        log($"Jogo retomado ({answer})");
                        // O botão que respondeu não pode chegar ao jogo.
                        var timer = Stopwatch.StartNew();
                        while (timer.ElapsedMilliseconds < 2000 && ReadInput(key, slot()) is { Confirm: true } or { Cancel: true }) Thread.Sleep(20);
                    }
                }
                finally
                {
                    pause.Reset();
                    if (reason == null) inputBlocked = false;
                }
                down = Down(key);
            }
            wasDown = down;
        }
        log(reason == null ? "RSLauncher encerrou sozinho ou por fora" : "Fechamento pedido: " + reason);
        CloseAll(launcher, gameRoot, log);
    }

    static bool Down(int key) => (GetAsyncKeyState(key) & 0x8000) != 0;

    public static PromptInput ReadInput(int key, int slot)
    {
        Pad pad = default;
        if (slot < 0 || XInputGetState((uint)slot, out pad) != 0) pad = default;
        bool Button(int mask) => (pad.Buttons & mask) != 0;
        // Setas do teclado, direcional ou analógico esquerdo.
        return new(Down(0x0D) || Button(0x1000), Down(key) || Button(0x2000),
            Down(0x25) || Button(0x0004) || pad.LX < -16000, Down(0x27) || Button(0x0008) || pad.LX > 16000,
            Down(0x26) || Button(0x0001) || pad.LY > 16000, Down(0x28) || Button(0x0002) || pad.LY < -16000,
            // Só no menu inicial: Page Up ou LB, Page Down ou RB, F5 ou Start.
            Down(0x21) || Button(0x0100), Down(0x22) || Button(0x0200), Down(0x74) || Button(0x0010),
            Down(key), PadButtons.Pressed(pad));
    }

    static void CloseAll(Process launcher, string gameRoot, Action<string> log)
    {
        // O RSLauncher reabre o jogo quando ele fecha; por isso sai primeiro.
        if (!launcher.HasExited) launcher.Kill();
        launcher.WaitForExit(5000);
        // Pedido normal de fechamento, para o jogo poder finalizar.
        var games = Games(gameRoot);
        foreach (var game in games) if (!game.HasExited) game.CloseMainWindow();
        var timer = Stopwatch.StartNew();
        foreach (var game in games)
            log(game.WaitForExit((int)Math.Max(0, 8000 - timer.ElapsedMilliseconds))
                ? $"Jogo fechado normalmente em {timer.ElapsedMilliseconds} ms" : "Jogo não respondeu em 8 s; forçando");
        foreach (var game in Games(gameRoot)) { game.Kill(); game.WaitForExit(5000); }
    }

    static bool GameFocused(Process launcher, string gameRoot)
    {
        GetWindowThreadProcessId(GetForegroundWindow(), out int id);
        return id == launcher.Id || Games(gameRoot).Any(game => game.Id == id);
    }

    static List<Process> Games(string gameRoot)
    {
        string expected = Path.Combine(gameRoot, "Binaries", "Win64", GameName + ".exe");
        var found = new List<Process>();
        foreach (var process in Process.GetProcessesByName(GameName))
        {
            try { if (string.Equals(process.MainModule?.FileName, expected, StringComparison.OrdinalIgnoreCase)) { found.Add(process); continue; } }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException) { }
            process.Dispose();
        }
        return found;
    }
}
