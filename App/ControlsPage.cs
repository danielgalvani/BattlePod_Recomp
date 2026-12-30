// Seção de controles do menu. A faixa do alto escolhe o tipo de controle; a lista abaixo mostra os comandos dele.
sealed class ControlsPage : IDisposable
{
    readonly string root;
    readonly Func<Hotas?> open;
    readonly MenuItem[] buttons, xbox, joystick;
    readonly MenuItem type, reverseY, reverseThrottle;
    readonly HotasInput?[] inputs;
    Hotas? hotas;
    HotasCapture? capture;

    public MenuPage Page { get; }
    public Hotas? Hotas => hotas;

    // open: troca a leitura dos aparelhos no autoteste.
    public ControlsPage(string root, Func<Hotas?>? open = null)
    {
        this.root = root;
        this.open = open ?? (() => new Hotas(root, _ => { }));
        inputs = HotasSettings.Load(root, _ => { }).Inputs;
        type = new(() => Texts.ControllerType, MenuKind.List, () => Texts.ControllerNames(type!.Selected == 0 || hotas is { Names.Length: > 0 }), HotasSettings.Enabled(root) ? 1 : 0, _ => ShowType());
        buttons = [.. Enumerable.Range(0, Bindings.Keys.Length).Select(action => new MenuItem(() => Texts.Actions[action], MenuKind.Button, () => PadButtons.Labels,
            Bindings.Index(root, action), Bindings.Keys[action] == "ButtonCoin" ? ShowCoin : null))];
        reverseY = new(() => Texts.ReverseY, MenuKind.Toggle, () => Texts.NoYes, Controller.ReverseY(root) ? 1 : 0);
        reverseThrottle = new(() => Texts.ReverseThrottle, MenuKind.Toggle, () => Texts.NoYes, Controller.ReverseThrottle(root) ? 1 : 0);
        xbox = [type, .. buttons, reverseY, reverseThrottle, new(() => Texts.Restore, MenuKind.Command, () => [""], 0, _ => Restore())];
        joystick = [type, .. Enumerable.Range(0, inputs.Length).Select(Input), new(() => Texts.Restore, MenuKind.Command, () => [""], 0, _ => Array.Clear(inputs))];
        Page = new(() => Texts.Controls, xbox) { Header = true, Revision = () => string.Join('|', hotas?.Names ?? []).GetHashCode() };
        ShowCoin(buttons[^1].Selected);
        ShowType();
    }

    static void ShowCoin(int button) => Texts.CoinButton = PadButtons.Labels[button];

    void ShowType()
    {
        Page.Items = type.Selected == 1 ? joystick : xbox;
        if (type.Selected == 1) hotas ??= open(); // Só procura aparelhos se o HOTAS for escolhido
    }

    void Restore()
    {
        for (int i = 0; i < buttons.Length; i++) buttons[i].Select(Bindings.Defaults[i]);
        reverseY.Select(1);
        reverseThrottle.Select(0);
    }

    MenuItem Input(int key)
    {
        bool axis = key < HotasSettings.Axes;
        return new(() => axis ? Texts.HotasAxes[key] : Texts.Actions[key - HotasSettings.Axes], MenuKind.Input, () => [Show(key)], 0)
        {
            Prompt = () => axis ? Texts.HotasPrompts[key] : Texts.PressButton,
            Begin = () => capture = hotas?.Capture(axis),
            Listen = () =>
            {
                if (capture?.Found is not { } found) return false;
                capture = null;
                Assign(key, axis ? found with { Inverted = found.Inverted != HotasSettings.Signs[key] < 0 } : found);
                return true;
            }
        };
    }

    HotasInput? Current(int key) => inputs[key] ?? hotas?.Defaults[key];

    string Show(int key)
    {
        if (inputs[key] is { } chosen) return Texts.HotasInput(chosen) + (chosen.Device == null ? "" : " · " + chosen.Device);
        return Texts.Automatic + (hotas?.Defaults[key] is { } found ? " (" + Texts.HotasInput(found) + ")" : "");
    }

    // Comando já usado em outra linha: as duas trocam, como nos botões do controle.
    void Assign(int key, HotasInput input)
    {
        static HotasInput? Place(HotasInput? item) => item == null ? null : item.Value with { Inverted = false };
        var before = Current(key);
        for (int other = 0; other < inputs.Length; other++)
            if (other != key && Place(Current(other)) == Place(input)) inputs[other] = before;
        inputs[key] = input;
    }

    public (string, string)[] Values
    {
        get
        {
            // As linhas do HOTAS só entram no arquivo de quem o usa.
            bool write = type.Selected == 1 || HotasSettings.Keys.Any(key => Settings.Load(root, key) != null);
            return [("Controller", type.Selected == 1 ? "hotas" : "xbox"), .. buttons.Select((item, action) => (Bindings.Keys[action], PadButtons.Names[item.Selected])),
                ("ReverseY", reverseY.Selected == 1 ? "on" : "off"), ("ReverseThrottle", reverseThrottle.Selected == 1 ? "on" : "off"),
                .. write ? HotasSettings.Keys.Select((key, i) => (key, inputs[i]?.ToString() ?? HotasSettings.Automatic)) : []];
        }
    }

    public void Dispose() { hotas?.Dispose(); hotas = null; }
}
