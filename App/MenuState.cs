enum MenuAction { None, Start, Close }
enum MenuKind { List, Radio, Slider }

// Textos lidos a cada uso: mudam junto com o idioma. "changed" avisa a cada escolha.
sealed class MenuItem(Func<string> title, MenuKind kind, Func<IReadOnlyList<string>> options, int selected, Action<int>? changed = null)
{
    public string Title => title();
    public MenuKind Kind => kind;
    public IReadOnlyList<string> Options => options();
    public int Selected { get; private set; } = selected;
    public bool CanChoose => Options.Count > 1;
    public void Select(int index)
    {
        Selected = Math.Clamp(index, 0, Math.Max(0, Options.Count - 1));
        changed?.Invoke(Selected);
    }
}

sealed class MenuPage(Func<string> title, params MenuItem[] items)
{
    public string Title => title();
    public MenuItem[] Items => items;
}

// Navegação do menu inicial, sem janela: seções no alto, itens da seção e o botão de iniciar, sempre presente.
sealed class MenuState(params MenuPage[] pages)
{
    public const int Tabs = -1;
    const int RepeatDelay = 12, RepeatEvery = 3; // Em leituras de 30 ms

    PromptInput previous = AllDown; // Só aceita um comando depois de vê-lo solto
    static PromptInput AllDown => new(true, true, true, true, true, true, true, true, true);
    int held;

    public IReadOnlyList<MenuPage> Pages => pages;
    public int Page { get; private set; }
    public MenuItem[] Items => pages[Page].Items;
    public int Play => Items.Length;                       // Posição do botão de iniciar
    public int Focus { get; private set; } = pages[0].Items.Length;
    public int Open { get; private set; } = -1;             // Lista aberta ou -1
    public int Highlight { get; private set; }
    public MenuItem? Current => Focus >= 0 && Focus < Play ? Items[Focus] : null;

    // Muda sempre que a tela precisa ser redesenhada.
    public (int, int, int, int, int) View => (Page, Focus, Open, Highlight, Current?.Selected ?? 0);

    public void Forget() => previous = AllDown;

    public MenuAction Update(PromptInput now)
    {
        var before = previous;
        previous = now;
        bool left = now.Left && !before.Left, right = now.Right && !before.Right;
        bool up = now.Up && !before.Up, down = now.Down && !before.Down;
        // Segurar para o lado continua movendo o volume.
        held = now.Left != now.Right && before.Left == now.Left && before.Right == now.Right ? held + 1 : 0;
        bool repeat = held >= RepeatDelay && held % RepeatEvery == 0 && Current?.Kind == MenuKind.Slider;

        if (now.Start && !before.Start) { CloseList(); return MenuAction.Start; }
        if (now.Cancel && !before.Cancel)
        {
            if (Open < 0) return MenuAction.Close;
            CloseList();
        }
        else if (now.Confirm && !before.Confirm)
        {
            if (Open >= 0) Choose(Highlight);
            else if (Focus == Play) return MenuAction.Start;
            else if (Focus == Tabs) Move(1);
            else if (Current!.Kind == MenuKind.List) OpenList(Focus);
            else if (Current.Kind == MenuKind.Radio) Current.Select((Current.Selected + 1) % Current.Options.Count);
        }
        else if (Open < 0 && now.Next != now.Previous && (now.Next && !before.Next || now.Previous && !before.Previous)) ShowPage(Page + (now.Next ? 1 : -1));
        else if (up != down) Move(down ? 1 : -1);
        else if (Open < 0 && (left != right || repeat))
        {
            int step = now.Right ? 1 : -1;
            if (Focus == Tabs) ShowPage(Page + step);
            else if (Current is { Kind: not MenuKind.List } item) item.Select(item.Selected + step);
        }
        return MenuAction.None;
    }

    void Move(int step)
    {
        if (Open >= 0) { Highlight = Math.Clamp(Highlight + step, 0, Items[Open].Options.Count - 1); return; }
        // Pula os itens com uma opção só.
        for (int next = Focus + step; next >= Tabs && next <= Play; next += step)
            if (next == Tabs || next == Play || Items[next].CanChoose) { Focus = next; return; }
    }

    public void ShowPage(int page)
    {
        page = Math.Clamp(page, 0, pages.Length - 1);
        if (page == Page) return;
        CloseList();
        bool onPlay = Focus == Play;
        Page = page;
        Focus = onPlay ? Play : Tabs;
    }

    public void OpenList(int item)
    {
        if (!Items[item].CanChoose) return;
        Focus = Open = item;
        Highlight = Items[item].Selected;
    }
    public void Set(int item, int index) { Focus = item; Items[item].Select(index); }
    public void CloseList() => Open = -1;
    public void Hover(int index) => Highlight = index;
    public void Choose(int index) { Items[Open].Select(index); CloseList(); }
}
