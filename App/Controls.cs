using System.Runtime.InteropServices;

[StructLayout(LayoutKind.Sequential)]
internal struct Pad
{
    public uint Packet;
    public ushort Buttons;
    public byte LT, RT;
    public short LX, LY, RX, RY;
}

internal readonly record struct Controls(byte SystemButtons, byte Main, byte View, byte Weapons,
                                         byte Throttle, byte X, byte Y)
{
    public static Controls Map(Pad pad, bool reverseY, bool reverseThrottle)
    {
        int b = pad.Buttons;
        int main = ((b & 0x10) != 0 ? 128 : 0) | ((b & 0x80) != 0 ? 64 : 0)
                 | ((b & 1) != 0 ? 32 : 0) | ((b & 2) != 0 ? 16 : 0)
                 | ((b & 0x4000) != 0 ? 2 : 0);
        int weapons = ((b & 0x1000) != 0 ? 1 : 0) | (pad.RT > 30 ? 2 : 0);
        return new((byte)((b & 64) != 0 ? 128 : 0), (byte)main,
                   (byte)((b & 4) != 0 ? 128 : 0), (byte)weapons,
                   Axis(pad.RY, reverseThrottle), Axis(pad.LX), Axis(pad.LY, !reverseY));
    }

    // Keep the neutral byte stable, then rescale each side to its full range.
    static byte Axis(int raw, bool invert = false)
    {
        const int dead = 4096;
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

    bool reverseY = true, reverseThrottle;
    long retryAt;
    public int Slot { get; private set; } = -1;
    public Controller(string path)
    {
        if (!File.Exists(path)) return;
        foreach (string line in File.ReadLines(path))
        {
            var pair = line.Split('=', 2, StringSplitOptions.TrimEntries);
            if (pair.Length != 2) continue;
            if (pair[0] == "Reverse Y Axis") reverseY = pair[1] == "1";
            if (pair[0] == "Reverse Throttle Axis") reverseThrottle = pair[1] == "1";
        }
    }

    public Controls Read()
    {
        if (Slot >= 0 && XInputGetState((uint)Slot, out var current) == 0)
            return Controls.Map(current, reverseY, reverseThrottle);
        Slot = -1;
        if (Environment.TickCount64 >= retryAt)
        {
            retryAt = Environment.TickCount64 + 1000;
            for (uint i = 0; i < 4; i++)
                if (XInputGetState(i, out var pad) == 0)
                {
                    Slot = (int)i;
                    return Controls.Map(pad, reverseY, reverseThrottle);
                }
        }
        return Controls.Map(default, reverseY, reverseThrottle);
    }
}
