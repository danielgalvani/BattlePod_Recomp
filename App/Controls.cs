using System.Runtime.InteropServices;

[StructLayout(LayoutKind.Sequential)]
internal struct Pad
{
    public uint Packet;
    public ushort Buttons;
    public byte LT, RT;
    public short LX, LY, RX, RY;
}

internal static class PadButtons
{
    // Nomes gravados no BattlePod.ini; os gatilhos usam bits que o XInput não ocupa.
    public static readonly string[] Names = ["A", "B", "X", "Y", "LB", "RB", "LT", "RT", "Start", "Back", "Up", "Down", "Left", "Right", "L3", "R3"];
    public static readonly string[] Labels = ["A", "B", "X", "Y", "LB", "RB", "LT", "RT", "Start", "Back", "D-pad ▲", "D-pad ▼", "D-pad ◄", "D-pad ►", "L3", "R3"];
    static readonly int[] bits = [0x1000, 0x2000, 0x4000, 0x8000, 0x100, 0x200, 0x10000, 0x20000, 0x10, 0x20, 1, 2, 4, 8, 0x40, 0x80];

    public static int Pressed(Pad pad) => pad.Buttons | (pad.LT > 30 ? 0x10000 : 0) | (pad.RT > 30 ? 0x20000 : 0);
    public static int Bit(int index) => bits[index];
    public static int First(int pressed) => Array.FindIndex(bits, bit => (pressed & bit) != 0);
}

// Botão de cada ação do jogador, em bits de PadButtons.
internal readonly record struct Bindings(int Fire, int Secondary, int View, int Start, int Coin)
{
    // Na ordem dos campos.
    public static readonly string[] Keys = ["ButtonFire", "ButtonSecondary", "ButtonView", "ButtonStart", "ButtonCoin"];
    public static readonly int[] Defaults = [7, 0, 12, 8, 9]; // RT, A, direcional esquerdo, Start, Back
    public static readonly Bindings Standard = From(Defaults);

    static Bindings From(int[] at) => new(PadButtons.Bit(at[0]), PadButtons.Bit(at[1]), PadButtons.Bit(at[2]), PadButtons.Bit(at[3]), PadButtons.Bit(at[4]));

    // Posição em PadButtons.Names; nome ausente ou desconhecido vale o padrão.
    public static int Index(string root, int action)
    {
        string? name = Settings.Load(root, Keys[action]);
        int index = Array.FindIndex(PadButtons.Names, item => string.Equals(item, name, StringComparison.OrdinalIgnoreCase));
        return index < 0 ? Defaults[action] : index;
    }
    public static Bindings Load(string root) => From([.. Enumerable.Range(0, Keys.Length).Select(action => Index(root, action))]);
}

internal readonly record struct Controls(byte SystemButtons, byte Main, byte View, byte Weapons,
                                         byte Throttle, byte X, byte Y, bool Coin = false)
{
    public static Controls Map(Pad pad, bool reverseY, bool reverseThrottle, Bindings? bindings = null, bool operatorMenu = true)
    {
        int b = PadButtons.Pressed(pad);
        var use = bindings ?? Bindings.Standard;
        // Funções do operador têm botão fixo e cedem o lugar se ele for escolhido para uma ação do jogador.
        int free = b & ~(use.Fire | use.Secondary | use.View | use.Start | use.Coin);
        int main = ((b & use.Start) != 0 ? 128 : 0) | ((free & 0x80) != 0 ? 64 : 0)
                 | ((free & 1) != 0 ? 32 : 0) | ((free & 2) != 0 ? 16 : 0)
                 | ((free & 0x4000) != 0 ? 2 : 0);
        int weapons = ((b & use.Secondary) != 0 ? 1 : 0) | ((b & use.Fire) != 0 ? 2 : 0);
        return new((byte)(operatorMenu && (free & 0x40) != 0 ? 128 : 0), (byte)main,
                   (byte)((b & use.View) != 0 ? 128 : 0), (byte)weapons,
                   Axis(pad.RY, reverseThrottle), Axis(pad.LX), Axis(pad.LY, !reverseY), (b & use.Coin) != 0);
    }

    // Eixos do HOTAS e, se faltar algum, o do controle. Os botões dos dois valem. As inversões do menu são só do controle.
    public Controls With(HotasState hotas, int dead) => this with
    {
        Main = (byte)(Main | (hotas.Start ? 128 : 0)), View = (byte)(View | (hotas.View ? 128 : 0)),
        Weapons = (byte)(Weapons | (hotas.Secondary ? 1 : 0) | (hotas.Fire ? 2 : 0)), Coin = Coin || hotas.Coin,
        Throttle = hotas.Throttle is int lever ? Axis(lever, false, dead) : Throttle,
        X = hotas.X is int x ? Axis(x, false, dead) : X, Y = hotas.Y is int y ? Axis(y, false, dead) : Y
    };

    // Keep the neutral byte stable, then rescale each side to its full range.
    static byte Axis(int raw, bool invert = false, int dead = 4096)
    {
        int value = invert ? -raw : raw;
        if (Math.Abs(value) <= dead) return 128;
        double fraction = Math.Min(1, (Math.Abs(value) - dead) / (32767.0 - dead));
        return (byte)Math.Round(128 + fraction * (value < 0 ? -128 : 127));
    }

    public byte Digital(int index) => index switch { 0 => Main, 1 => View, 2 => Weapons, _ => 0 };
    public byte Analog(int channel) => channel switch { 1 => Throttle, 2 => X, 3 => Y, _ => 128 };
}

internal sealed class Controller
{
    [DllImport("xinput1_4.dll", ExactSpelling = true)]
    static extern uint XInputGetState(uint index, out Pad pad);

    bool reverseY, reverseThrottle, operatorMenu;
    Bindings bindings;
    long retryAt;
    public int Slot { get; private set; } = -1;
    public Controller(string root) => Configure(root);

    // Repetido depois do menu, que pode mudar as escolhas.
    public void Configure(string root)
    {
        reverseY = ReverseY(root);
        reverseThrottle = ReverseThrottle(root);
        bindings = Bindings.Load(root);
        operatorMenu = OperatorMenu(root);
    }
    public static bool ReverseY(string root) => Settings.Load(root, "ReverseY") != "off";
    public static bool ReverseThrottle(string root) => Settings.Load(root, "ReverseThrottle") == "on";
    // Desligado por padrão: L3 abre o menu do gabinete, e sair dele reinicia o jogo.
    public static bool OperatorMenu(string root) => string.Equals(Settings.Load(root, "OperatorMenu"), "on", StringComparison.OrdinalIgnoreCase);
    Controls Map(Pad pad) => Controls.Map(pad, reverseY, reverseThrottle, bindings, operatorMenu);

    public Hotas? Hotas { get; set; } // Só com Controller=hotas

    public Controls Read()
    {
        var pad = ReadPad();
        return Hotas is { } hotas ? pad.With(hotas.State, hotas.DeadZone) : pad;
    }

    Controls ReadPad()
    {
        if (Slot >= 0 && XInputGetState((uint)Slot, out var current) == 0)
            return Map(current);
        Slot = -1;
        if (Environment.TickCount64 >= retryAt)
        {
            retryAt = Environment.TickCount64 + 1000;
            for (uint i = 0; i < 4; i++)
                if (XInputGetState(i, out var pad) == 0)
                {
                    Slot = (int)i;
                    return Map(pad);
                }
        }
        return Map(default);
    }
}
