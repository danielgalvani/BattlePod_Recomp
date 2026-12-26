using System.Drawing;

// Tamanho e modo da tela do jogo, aplicados pela BattlePodGame.dll. As escolhas ficam em BattlePod.ini, ao lado do BattlePod.exe.
// O arquivo também guarda Camera, sem item no menu: só "on" libera a câmera do computador para o jogo.
static class Resolution
{
    public const string Default = "1920x1080";
    public static readonly string[] Modes = ["windowed", "borderless", "fullscreen"];
    public static readonly string[] ModeNames = ["Windowed", "Borderless full screen", "Full screen"];

    // Em janela, a resolução é o tamanho dela. Em tela cheia, é o tamanho em que o jogo desenha.
    public static (string Window, string? Render) Apply(string mode, string size, Size screen) =>
        mode == "windowed" ? (size, null) : ($"{screen.Width}x{screen.Height}", size);

    // Só 16:9, a proporção original do jogo: outra distorceria a imagem.
    static readonly Size[] Sizes = [new(1280, 720), new(1600, 900), new(1920, 1080), new(2560, 1440), new(3840, 2160)];

    public static List<string> List(Size screen)
    {
        var fit = Sizes.Where(size => size.Width <= screen.Width && size.Height <= screen.Height).ToList();
        if (fit.Count == 0) fit.Add(Sizes[0]);
        return fit.Select(size => $"{size.Width}x{size.Height}").ToList();
    }

    // Sem escolha válida para esta tela, usa o tamanho original ou o maior que couber.
    public static int Pick(List<string> list, string? saved)
    {
        int index = list.IndexOf(saved ?? "");
        if (index < 0) index = list.IndexOf(Default);
        return index < 0 ? list.Count - 1 : index;
    }

    static string FilePath(string root) => Path.Combine(root, "BattlePod.ini");

    public static string? Load(string root, string key)
    {
        try
        {
            return File.ReadLines(FilePath(root)).Select(line => line.Split('=', 2))
                .Where(pair => pair.Length == 2 && pair[0].Trim() == key).Select(pair => pair[1].Trim()).FirstOrDefault();
        }
        catch (IOException) { return null; }
    }

    public static bool Camera(string root) => string.Equals(Load(root, "Camera"), "on", StringComparison.OrdinalIgnoreCase);

    public static void Save(string root, string size, string mode)
    {
        if (Load(root, "Resolution") != size || Load(root, "Mode") != mode || Load(root, "Camera") == null)
            File.WriteAllText(FilePath(root), $"[BattlePod]\r\nResolution={size}\r\nMode={mode}\r\nCamera={(Camera(root) ? "on" : "off")}\r\n");
    }
}