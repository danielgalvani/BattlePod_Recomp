// Escolhas do usuário em BattlePod.ini, ao lado do BattlePod.exe.
static class Settings
{
    static string FilePath(string root) => Path.Combine(root, "BattlePod.ini");

    static List<string> Lines(string root)
    {
        try { return [.. File.ReadAllLines(FilePath(root))]; }
        catch (IOException) { return []; }
    }

    static bool Is(string line, string key) => line.Split('=', 2) is { Length: 2 } pair && pair[0].Trim() == key;

    public static string? Load(string root, string key) =>
        Lines(root).Find(line => Is(line, key))?.Split('=', 2)[1].Trim();

    // Camera não tem item no menu: só "on" libera a câmera do computador para o jogo.
    public static bool Camera(string root) => string.Equals(Load(root, "Camera"), "on", StringComparison.OrdinalIgnoreCase);

    // Troca só as chaves informadas; o resto do arquivo é preservado.
    public static void Save(string root, params (string Key, string Value)[] values)
    {
        var lines = Lines(root);
        var before = lines.ToArray();
        if (lines.Count == 0) lines.Add("[BattlePod]");
        if (Load(root, "Camera") == null) values = [.. values, ("Camera", "off")];
        foreach (var (key, value) in values)
        {
            int index = lines.FindIndex(line => Is(line, key));
            if (index < 0) lines.Add($"{key}={value}"); else lines[index] = $"{key}={value}";
        }
        if (!lines.SequenceEqual(before)) File.WriteAllLines(FilePath(root), lines);
    }
}
