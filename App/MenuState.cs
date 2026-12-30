enum MenuAction { None, Start, Close }
enum MenuKind { List, Radio, Slider, Button, Toggle, Command, Switch } // Switch: a opção 0 é ligado

// Textos lidos a cada uso: mudam junto com o idioma. "changed" avisa a cada escolha.
sealed class MenuItem(Func<string> title, MenuKind kind, Func<IReadOnlyList<string>> options, int selected, Action<int>? changed = null)
{
    public string Title => title();
    public MenuKind Kind => kind;
    public IReadOnlyList<string> Options => options();
    public int Selected { get; private set; } = selected;
    public bool CanChoose => kind == MenuKind.Command || Options.Count > 1;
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
    // Muitos itens: uma linha para cada, com o título dentro.
    public bool Compact => items[0].Kind >= MenuKind.Button;
}

// Navegação do menu inicial, sem janela: seções no alto, itens da seção e o botão de iniciar, sempre presente.
sealed class MenuState(params MenuPage[] pages)
{
    public const int Tabs = -1;
    const int RepeatDelay = 12, RepeatEvery = 3, CaptureTime = 200; // Em leituras de 30 ms

    PromptInput previous = AllDown; // Só aceita um comando depois de vê-lo solto
    static PromptInput AllDown => new(true, true, true, true, true, true, true, true, true, true, -1);
    int held, version, waited;

    public IReadOnlyList<MenuPage> Pages => pages;
    public int Page { get; private set; }
    public MenuItem[] Items => pages[Page].Items;
    public int Play => Items.Length;                       // Posição do botão de iniciar
    public int Focus { get; private set; } = pages[0].Items.Length;
    public int Open { get; private set; } = -1;             // Lista aberta ou -1
    public int Highlight { get; private set; }
    public int Capture { get; private set; } = -1;          // Ação esperando um botão do controle ou -1
    public MenuItem? Current => Focus >= 0 && Focus < Play ? Items[Focus] : null;

    // Muda sempre que a tela precisa ser redesenhada.
    public (int, int, int, int, int, int) View => (Page, Focus, Open, Highlight, Current?.Selected ?? 0, version);

    public void Forget() => previous = AllDown;

    public MenuAction Update(PromptInput now)
    {
        var before = previous;
        previous = now;
        if (Capture >= 0)
        {
            int button = PadButtons.First(now.Pressed & ~before.Pressed);
            if (now.Escape && !before.Escape || ++waited > CaptureTime) CancelCapture();
            else if (button >= 0) Assign(button);
            return MenuAction.None;
        }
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
            else if (Current.Kind >= MenuKind.Button) Activate(Focus);
            else if (Current.Kind == MenuKind.Radio) Current.Select((Current.Selected + 1) % Current.Options.Count);
        }
        else if (Open < 0 && now.Next != now.Previous && (now.Next && !before.Next || now.Previous && !before.Previous)) ShowPage(Page + (now.Next ? 1 : -1));
        else if (up != down) Move(down ? 1 : -1);
        else if (Open < 0 && (left != right || repeat))
        {
            int step = now.Right ? 1 : -1;
            if (Focus == Tabs) ShowPage(Page + step);
            else if (Current is { Kind: MenuKind.Switch } onOff) onOff.Select(now.Right ? 0 : 1); // Para o lado em que a chave anda
            else if (Current is { Kind: MenuKind.Radio or MenuKind.Slider or MenuKind.Toggle } item) item.Select(item.Selected + step);
        }
        return MenuAction.None;
    }

    // Confirmação de um item com o título dentro da linha.
    public void Activate(int item)
    {
        Focus = item;
        version++;
        var target = Items[item];
        if (target.Kind == MenuKind.Button) { Capture = item; waited = 0; }
        else target.Select(target.Kind is MenuKind.Toggle or MenuKind.Switch ? 1 - target.Selected : 0);
    }
    public void CancelCapture() { Capture = -1; version++; }

    // Botão já usado por outra ação: as duas trocam, para nenhuma ficar sem.
    void Assign(int button)
    {
        var target = Items[Capture];
        Array.Find(Items, item => item != target && item.Kind == MenuKind.Button && item.Selected == button)?.Select(target.Selected);
        target.Select(button);
        CancelCapture();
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
