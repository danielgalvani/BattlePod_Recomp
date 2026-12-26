enum MenuAction { None, Start, Close }

// Navegação do menu inicial, sem janela: listas, uma linha de botões de opção e o botão de iniciar.
sealed class MenuState(int[] counts, int[] selected, int radios, int radio)
{
    PromptInput previous = AllDown; // Só aceita um comando depois de vê-lo solto
    static PromptInput AllDown => new(true, true, true, true, true, true);

    public int Lists => counts.Length;
    public int Radios => counts.Length;  // Posição da linha de botões de opção
    public int Play => counts.Length + 1; // Posição do botão de iniciar
    public int Focus { get; private set; } = counts.Length + 1;
    public int Radio { get; private set; } = radio;
    public int Open { get; private set; } = -1;             // Lista aberta ou -1
    public int Highlight { get; private set; }
    public int Selected(int list) => selected[list];
    public bool CanChoose(int list) => counts[list] > 1;

    public void Forget() => previous = AllDown;

    public MenuAction Update(PromptInput now)
    {
        var before = previous;
        previous = now;
        bool left = now.Left && !before.Left, right = now.Right && !before.Right;
        bool up = now.Up && !before.Up, down = now.Down && !before.Down;
        if (now.Cancel && !before.Cancel)
        {
            if (Open < 0) return MenuAction.Close;
            CloseList();
        }
        else if (now.Confirm && !before.Confirm)
        {
            if (Open >= 0) Choose(Highlight);
            else if (Focus < Lists) OpenList(Focus);
            else if (Focus == Radios) SetRadio((Radio + 1) % radios);
            else return MenuAction.Start;
        }
        else if (up != down) Move(down ? 1 : -1);
        else if (left != right && Focus == Radios) SetRadio(Math.Clamp(Radio + (right ? 1 : -1), 0, radios - 1));
        return MenuAction.None;
    }

    void Move(int step)
    {
        if (Open >= 0) { Highlight = Math.Clamp(Highlight + step, 0, counts[Open] - 1); return; }
        // Pula as listas com uma opção só.
        for (int next = Focus + step; next >= 0 && next <= Play; next += step)
            if (next >= Lists || CanChoose(next)) { Focus = next; return; }
    }

    public void OpenList(int list)
    {
        if (!CanChoose(list)) return;
        Focus = Open = list;
        Highlight = selected[list];
    }
    public void SetRadio(int index) { Focus = Radios; Radio = index; }
    public void CloseList() => Open = -1;
    public void Hover(int index) => Highlight = index;
    public void Choose(int index) { selected[Open] = index; CloseList(); }
}