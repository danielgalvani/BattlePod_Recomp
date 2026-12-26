enum MenuAction { None, Start, Close }

// Navegação do menu inicial, sem janela: placa de vídeo (lista) e botão de iniciar.
sealed class MenuState(int gpus, int selected)
{
    PromptInput previous = AllDown; // Só aceita um comando depois de vê-lo solto
    static PromptInput AllDown => new(true, true, true, true, true, true);

    public int Gpus => gpus;
    public bool CanChoose => gpus > 1;
    public int Selected { get; private set; } = selected;
    public int Highlight { get; private set; } = selected;
    public bool Open { get; private set; }
    public bool OnList { get; private set; } // Falso: foco no botão de iniciar

    public void Forget() => previous = AllDown;

    public MenuAction Update(PromptInput now)
    {
        var before = previous;
        previous = now;
        bool up = now.Up && !before.Up, down = now.Down && !before.Down;
        if (now.Cancel && !before.Cancel)
        {
            if (!Open) return MenuAction.Close;
            Open = false;
        }
        else if (now.Confirm && !before.Confirm)
        {
            if (Open) Choose(Highlight);
            else if (OnList) OpenList();
            else return MenuAction.Start;
        }
        else if (up != down)
        {
            if (Open) Highlight = Math.Clamp(Highlight + (down ? 1 : -1), 0, gpus - 1);
            else OnList = up && CanChoose;
        }
        return MenuAction.None;
    }

    public void OpenList()
    {
        if (!CanChoose) return;
        OnList = Open = true;
        Highlight = Selected;
    }
    public void CloseList() => Open = false;
    public void Hover(int index) => Highlight = index;
    public void Choose(int index) { Selected = Highlight = index; Open = false; }
}