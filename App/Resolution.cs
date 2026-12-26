using System.Drawing;

// Tamanho da janela do jogo. A BattlePodGame.dll aplica o valor de BATTLEPOD_WINDOW.
// A escolha fica em BattlePod.ini, ao lado do BattlePod.exe.
static class Resolution
{
    public const string Default = "1920x1080";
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

    public static string? Load(string root)
    {
        try
        {
            return File.ReadLines(FilePath(root)).Select(line => line.Split('=', 2))
                .Where(pair => pair.Length == 2 && pair[0].Trim() == "Resolution").Select(pair => pair[1].Trim()).FirstOrDefault();
        }
        catch (IOException) { return null; }
    }

    public static void Save(string root, string value)
    {
        if (Load(root) != value) File.WriteAllText(FilePath(root), $"[BattlePod]\r\nResolution={value}\r\n");
    }
}