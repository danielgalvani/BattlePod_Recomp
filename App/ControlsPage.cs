// Seção de controles do menu: botão de cada ação, inversões e volta ao padrão.
sealed class ControlsPage
{
    readonly MenuItem[] buttons;
    readonly MenuItem reverseY, reverseThrottle;

    public MenuPage Page { get; }

    public ControlsPage(string root)
    {
        buttons = [.. Enumerable.Range(0, Bindings.Keys.Length).Select(action => new MenuItem(() => Texts.Actions[action], MenuKind.Button, () => PadButtons.Labels,
            Bindings.Index(root, action), Bindings.Keys[action] == "ButtonCoin" ? ShowCoin : null))];
        reverseY = new(() => Texts.ReverseY, MenuKind.Toggle, () => Texts.NoYes, Controller.ReverseY(root) ? 1 : 0);
        reverseThrottle = new(() => Texts.ReverseThrottle, MenuKind.Toggle, () => Texts.NoYes, Controller.ReverseThrottle(root) ? 1 : 0);
        var restore = new MenuItem(() => Texts.Restore, MenuKind.Command, () => [""], 0, _ => Restore());
        Page = new(() => Texts.Controls, [.. buttons, reverseY, reverseThrottle, restore]);
        ShowCoin(buttons[^1].Selected);
    }

    static void ShowCoin(int button) => Texts.CoinButton = PadButtons.Labels[button];

    void Restore()
    {
        for (int i = 0; i < buttons.Length; i++) buttons[i].Select(Bindings.Defaults[i]);
        reverseY.Select(1);
        reverseThrottle.Select(0);
    }

    public (string, string)[] Values => [.. buttons.Select((item, action) => (Bindings.Keys[action], PadButtons.Names[item.Selected])),
        ("ReverseY", reverseY.Selected == 1 ? "on" : "off"), ("ReverseThrottle", reverseThrottle.Selected == 1 ? "on" : "off")];
}
