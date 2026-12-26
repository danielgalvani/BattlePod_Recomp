// Opções que no fliperama ficam no menu de operador. A BattlePodGame.dll as entrega ao launcher no lugar das salvas por ele.
sealed record GameOption(string Key, string Variable, string Environment, int Default, string[] Values, Func<string[]> Names, int[] Codes)
{
    public int Index(string? value) => Array.FindIndex(Values, item => string.Equals(item, value, StringComparison.OrdinalIgnoreCase));
}

static class GameOptions
{
    static readonly string[] Levels = [.. Enumerable.Range(0, 16).Select(level => level.ToString())];

    public static readonly GameOption Difficulty = new("Difficulty", "varGameDifficulty", "BATTLEPOD_DIFFICULTY", 2,
        ["nodeath", "easy", "normal", "hard", "veryhard"], () => Texts.Difficulties, [0, 1, 2, 3, 4]);
    public static readonly GameOption Volume = new("Volume", "varSndVolumeGame", "BATTLEPOD_VOLUME", 10, Levels, () => Levels, [.. Enumerable.Range(0, 16)]);
    public static readonly GameOption DemoVolume = new("DemoVolume", "varSndVolumeAttract", "BATTLEPOD_DEMO_VOLUME", 10, Levels, () => Levels, [.. Enumerable.Range(0, 16)]);
    public static readonly GameOption FreePlay = new("FreePlay", "varFreePlay", "BATTLEPOD_FREE_PLAY", 1, ["on", "off"], () => Texts.FreePlayNames, [1, 0]);
    // Só os idiomas que têm textos na pasta do jogo, mais o português: nele só as nossas janelas mudam e o jogo fica em inglês.
    public static readonly GameOption Language = new("Language", "varSettingLanguage", "BATTLEPOD_LANGUAGE", 0,
        ["ENG", "SPA", "RUS", "IND", "THA", "POR"], () => Texts.Languages, [0, 4, 5, 7, 8, 0]);

    public static readonly GameOption[] All = [Difficulty, Volume, DemoVolume, FreePlay, Language];

    // Sem escolha no BattlePod.ini, mostra o que está salvo no menu de operador.
    public static int Current(string root, GameOption option)
    {
        int index = option.Index(Settings.Load(root, option.Key));
        if (index < 0) index = Array.IndexOf(option.Codes, Operator(root, option.Variable) ?? option.Default);
        return index < 0 ? Array.IndexOf(option.Codes, option.Default) : index;
    }

    public static void Apply(string root)
    {
        foreach (var option in All)
        {
            int index = option.Index(Settings.Load(root, option.Key));
            Environment.SetEnvironmentVariable(option.Environment, index < 0 ? null : option.Codes[index].ToString());
        }
    }

    // O launcher mantém duas cópias; o contador no byte 4 diz qual é a mais nova.
    static int? Operator(string root, string variable)
    {
        byte[]? newest = null;
        foreach (string drive in new[] { "f", "g" })
        {
            try
            {
                byte[] data = File.ReadAllBytes(Path.Combine(root, "Launcher", "OpenParrot", drive, "TestModeData.bin", "TestModeData.bin"));
                if (data.Length > 52 && (newest == null || BitConverter.ToUInt32(data, 4) > BitConverter.ToUInt32(newest, 4))) newest = data;
            }
            catch (IOException) { }
        }
        return newest == null ? null : Find(newest, variable);
    }

    // Registro: nome terminado em zero, tipo (3 = inteiro) e, 8 bytes depois do tipo, o valor.
    public static int? Find(byte[] data, string variable)
    {
        byte[] name = System.Text.Encoding.ASCII.GetBytes("\0" + variable + "\0");
        // O nome vem logo após o registro anterior, que nem sempre termina em zero.
        for (int at = data.AsSpan().IndexOf(name.AsSpan(1)); at >= 0;)
        {
            int value = at + name.Length - 1;
            if (value + 12 <= data.Length && BitConverter.ToUInt16(data, value) == 3) return BitConverter.ToInt32(data, value + 8);
            int next = data.AsSpan(value).IndexOf(name.AsSpan(1));
            at = next < 0 ? -1 : value + next;
        }
        return null;
    }
}
