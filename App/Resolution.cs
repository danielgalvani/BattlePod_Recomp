using System.Drawing;

// Tamanho e modo da tela do jogo, aplicados pela BattlePodGame.dll.
static class Resolution
{
    public const string Default = "1920x1080";
    public static readonly string[] Modes = ["windowed", "borderless", "fullscreen"];

    // Em janela, a resolução é o tamanho dela. Em tela cheia, é o tamanho em que o jogo desenha.
    public static (string Window, string? Render) Apply(string mode, string size, Size screen) =>
        mode != "windowed" ? ($"{screen.Width}x{screen.Height}", size) : (size, Wide(Parse(size)) ? Sharp(Parse(size)) : null);

    static Size Parse(string size) => size.Split('x') is [var width, var height] ? new(int.Parse(width), int.Parse(height)) : throw new FormatException(size);
    static bool Wide(Size size) => size.Width * 9 > size.Height * 16 + 16;

    // Em janela o jogo desenha com 3520 de largura e reduz, o que suaviza a imagem. Em ultrawide, só a altura muda.
    static string Sharp(Size size) => $"3520x{3520 * size.Height / size.Width}";

    // 16:9 é a proporção original do jogo. Nas outras, a BattlePodGame.dll amplia a visão lateral.
    static readonly (string Aspect, string[] Sizes)[] all =
    [
        ("16:9", ["1280x720", "1600x900", "1920x1080", "2560x1440", "3840x2160"]),
        ("21:9", ["2560x1080", "3440x1440", "3840x1600", "5120x2160"]),
        ("32:9", ["2560x720", "3840x1080", "5120x1440"]),
    ];

    static List<string> Fit(string[] sizes, Size screen) =>
        sizes.Where(size => Parse(size) is var parsed && parsed.Width <= screen.Width && parsed.Height <= screen.Height).ToList();

    // Proporções com alguma resolução que caiba na tela; a original está sempre disponível.
    public static List<string> Aspects(Size screen) =>
        all.Where((entry, index) => index == 0 || Fit(entry.Sizes, screen).Count > 0).Select(entry => entry.Aspect).ToList();

    // Proporção da resolução salva, como posição na lista de Aspects.
    public static int Aspect(List<string> aspects, string? saved) =>
        Math.Max(0, aspects.IndexOf(all.FirstOrDefault(entry => entry.Sizes.Contains(saved)).Aspect ?? ""));

    public static List<string> List(Size screen, string aspect)
    {
        var sizes = all.First(entry => entry.Aspect == aspect).Sizes;
        var fit = Fit(sizes, screen);
        return fit.Count > 0 ? fit : [sizes[0]];
    }

    // Sem escolha válida para esta tela, usa o tamanho original ou o maior que couber.
    public static int Pick(List<string> list, string? saved)
    {
        int index = list.IndexOf(saved ?? "");
        if (index < 0) index = list.IndexOf(Default);
        return index < 0 ? list.Count - 1 : index;
    }
}
