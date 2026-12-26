using System.Drawing;

// Tamanho e modo da tela do jogo, aplicados pela BattlePodGame.dll.
static class Resolution
{
    public const string Default = "1920x1080";
    public static readonly string[] Modes = ["windowed", "borderless", "fullscreen"];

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
}
