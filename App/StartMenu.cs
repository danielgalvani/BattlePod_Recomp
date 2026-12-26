using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// Tela inicial. Depois de iniciar, fica em "Iniciando..." até a janela do jogo aparecer.
sealed class StartMenu : Form
{
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr window);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);

    readonly Func<PromptInput> read;
    readonly System.Windows.Forms.Timer timer = new() { Interval = 30 };
    readonly TaskCompletionSource<bool> choice = new(TaskCreationOptions.RunContinuationsAsynchronously);
    readonly Stopwatch starting = new();
    static readonly string[] Titles = ["PLACA DE VÍDEO", "RESOLUÇÃO"];
    readonly Rectangle play, close;
    readonly Rectangle[] boxes, radios;
    readonly IReadOnlyList<string>[] options;
    readonly MenuState state;
    readonly float scale;
    Point mouse = new(-1, -1);
    Thread? thread;

    public int Mode => state.Radio;
    public int Selected(int list) => state.Selected(list);

    StartMenu(Rectangle area, Func<PromptInput> read, IReadOnlyList<string>[] options, int[] selected, int mode)
    {
        this.read = read;
        this.options = options;
        state = new MenuState(options.Select(list => list.Count).ToArray(), selected, Resolution.Modes.Length, mode);
        scale = Math.Clamp(area.Height / 1080f, 0.6f, 3f);
        Text = "Battle Pod";
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        DoubleBuffered = true;
        BackColor = Theme.Background;
        Size = new Size(S(760), S(750));
        Location = new Point(area.X + (area.Width - Width) / 2, area.Y + (area.Height - Height) / 2);
        boxes = [new Rectangle(S(120), S(228), S(520), S(60)), new Rectangle(S(120), S(338), S(520), S(60))];
        int each = S(680) / Resolution.Modes.Length;
        radios = Resolution.Modes.Select((_, i) => new Rectangle(S(40) + i * each, S(446), each, S(48))).ToArray();
        play = new Rectangle(S(200), S(524), S(360), S(92));
        close = new Rectangle(Width - S(60), S(12), S(48), S(48));
        timer.Tick += (_, _) => Poll();
        MouseMove += (_, e) =>
        {
            if (e.Location == mouse) return; // O Windows repete o aviso com o mouse parado; não pode desfazer a escolha do controle
            mouse = e.Location;
            int item = ItemAt(e.Location);
            if (item >= 0 && item != state.Highlight) { state.Hover(item); Invalidate(); }
            bool active = !starting.IsRunning && (item >= 0 || close.Contains(e.Location) ||
                (state.Open < 0 && (RadioAt(e.Location) >= 0 || play.Contains(e.Location) || (BoxAt(e.Location) is int box and >= 0 && state.CanChoose(box)))));
            Cursor = active ? Cursors.Hand : Cursors.Default;
        };
        MouseClick += (_, e) =>
        {
            if (starting.IsRunning) return;
            if (state.Open >= 0)
            {
                if (ItemAt(e.Location) is int item and >= 0) state.Choose(item); else state.CloseList();
                Invalidate();
            }
            else if (BoxAt(e.Location) is int box and >= 0) { state.OpenList(box); Invalidate(); }
            else if (RadioAt(e.Location) is int mark and >= 0) { state.SetRadio(mark); Invalidate(); }
            else if (play.Contains(e.Location)) Begin();
            else if (close.Contains(e.Location)) Close();
        };
        FormClosed += (_, _) => choice.TrySetResult(false);
    }

    int S(int value) => (int)Math.Round(value * scale);

    // Item da lista aberta
    Rectangle Item(int index) => new(boxes[state.Open].X, boxes[state.Open].Bottom + index * S(44), boxes[state.Open].Width, S(44));

    int RadioAt(Point point) => Array.FindIndex(radios, radio => radio.Contains(point));
    int BoxAt(Point point) => Array.FindIndex(boxes, box => box.Contains(point));

    int ItemAt(Point point)
    {
        for (int i = 0; state.Open >= 0 && i < options[state.Open].Count; i++) if (Item(i).Contains(point)) return i;
        return -1;
    }

    protected override void OnShown(EventArgs e) { base.OnShown(e); Activate(); timer.Start(); }

    void Poll()
    {
        if (starting.IsRunning) { WaitForGame(); return; }
        if (ActiveForm != this) { state.Forget(); return; }
        var shown = (state.Open, state.Focus, state.Highlight, state.Radio);
        var action = state.Update(read());
        if (action == MenuAction.Close) Close();
        else if (action == MenuAction.Start) Begin();
        else if (shown != (state.Open, state.Focus, state.Highlight, state.Radio)) Invalidate();
    }

    void Begin()
    {
        starting.Start();
        timer.Interval = 100;
        Cursor = Cursors.Default;
        Invalidate();
        choice.TrySetResult(true);
    }

    void WaitForGame()
    {
        foreach (var process in Process.GetProcessesByName("SWArcGame-Win64-Shipping"))
            using (process)
            {
                IntPtr window = process.MainWindowHandle;
                if (window == IntPtr.Zero || IsIconic(window)) continue;
                SetForegroundWindow(window); // Entrega o foco ao jogo antes de sumir
                Close();
                return;
            }
        if (starting.Elapsed.TotalSeconds > 60) Close();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        bool busy = starting.IsRunning;
        using var accent = new SolidBrush(Theme.Accent);
        using var panel = new SolidBrush(Theme.Panel);
        using var muted = new SolidBrush(Theme.Muted);
        using var border = new Pen(accent, Math.Max(2, S(3)));
        using var over = Theme.Font(24 * scale);
        using var title = Theme.Font(68 * scale);
        using var label = Theme.Font(32 * scale);
        using var hint = Theme.Font(20 * scale, strong: false);
        using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawRectangle(border, S(2), S(2), Width - S(5), Height - S(5));
        g.DrawString("STAR WARS", over, accent, new RectangleF(0, S(44), Width, S(40)), center);
        g.DrawString("BATTLE POD", title, Brushes.White, new RectangleF(0, S(80), Width, S(100)), center);
        using var option = Theme.Font(23 * scale);
        using var left = new StringFormat(StringFormatFlags.NoWrap)
            { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter };
        void Row(Rectangle box, string text, bool marked)
        {
            g.FillRectangle(marked ? accent : panel, box);
            g.DrawString(text, option, marked ? Brushes.Black : Brushes.White,
                new RectangleF(box.X + S(20), box.Y, box.Width - S(70), box.Height), left);
        }
        for (int i = 0; i < boxes.Length; i++)
        {
            var box = boxes[i];
            bool focused = state.Focus == i && state.Open < 0 && !busy;
            g.DrawString(Titles[i], hint, muted, new RectangleF(box.X, box.Y - S(34), box.Width, S(32)), center);
            Row(box, options[i].Count > 0 ? options[i][state.Selected(i)] : "Padrão do Windows", focused);
            if (state.CanChoose(i) && !busy)
                g.DrawString(state.Open == i ? "▲" : "▼", hint, focused ? Brushes.Black : accent,
                    new RectangleF(box.Right - S(56), box.Y, S(48), box.Height), center);
        }
        g.DrawString("TELA", hint, muted, new RectangleF(0, S(412), Width, S(32)), center);
        bool onRadios = state.Focus == state.Radios && !busy;
        for (int i = 0; i < radios.Length; i++)
        {
            // Bolinha e texto centralizados no espaço da opção.
            var box = radios[i];
            string text = Resolution.ModeNames[i];
            float dot = S(22), gap = S(10), textWidth = g.MeasureString(text, option).Width;
            float x = box.X + (box.Width - dot - gap - textWidth) / 2, y = box.Y + (box.Height - dot) / 2f;
            bool marked = i == state.Radio;
            using var ring = new Pen(marked && !busy ? Theme.Accent : Theme.Muted, S(2));
            g.DrawEllipse(ring, x, y, dot, dot);
            if (marked) g.FillEllipse(busy ? muted : accent, x + S(6), y + S(6), dot - S(12), dot - S(12));
            g.DrawString(text, option, marked && onRadios ? accent : Brushes.White,
                new RectangleF(x + dot + gap, box.Y, textWidth + S(4), box.Height), left);
        }
        if (onRadios) g.DrawRectangle(border, S(40), S(442), S(680), S(56));
        bool onPlay = !busy && state.Focus == state.Play;
        g.FillRectangle(onPlay ? accent : panel, play);
        g.DrawString(busy ? "Iniciando..." : "Iniciar jogo", label, onPlay ? Brushes.Black : Brushes.White, play, center);
        if (busy) return;
        g.DrawString("×", label, muted, close, center);
        string keys = state.Open >= 0 ? "▲ ▼ escolher     Enter / A confirmar     Esc / B voltar"
            : onRadios ? "◄ ► escolher     ▲ ▼ mover     Esc / B fechar"
            : "▲ ▼ mover     Enter / A selecionar     Esc / B fechar";
        g.DrawString(keys, hint, muted, new RectangleF(0, S(690), Width, S(40)), center);
        if (state.Open < 0) return;
        var items = options[state.Open];
        for (int i = 0; i < items.Count; i++) Row(Item(i), items[i], i == state.Highlight);
        g.DrawRectangle(border, Item(0).X, Item(0).Y, Item(0).Width, items.Count * S(44));
    }

    protected override void Dispose(bool disposing) { if (disposing) timer.Dispose(); base.Dispose(disposing); }

    // Retorna quando o usuário inicia o jogo (a janela continua aberta) ou null se ele fechar o menu.
    public static StartMenu? Ask(Func<PromptInput> read, IReadOnlyList<string>[] options, int[] selected, int mode)
    {
        var ready = new TaskCompletionSource<StartMenu>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            StartMenu? form = null;
            try
            {
                form = new StartMenu(Screen.PrimaryScreen!.WorkingArea, read, options, selected, mode);
                ready.SetResult(form);
                Application.Run(form);
            }
            catch (Exception ex) { if (!ready.TrySetException(ex)) form?.choice.TrySetException(ex); }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        var menu = ready.Task.GetAwaiter().GetResult();
        menu.thread = thread;
        return menu.choice.Task.GetAwaiter().GetResult() ? menu : null;
    }

    // Usado se a abertura falhar ou terminar antes de o jogo aparecer.
    public void Finish()
    {
        try { if (!IsDisposed && IsHandleCreated) BeginInvoke(Close); }
        catch (InvalidOperationException) { } // A janela já fechou
        thread?.Join(3000);
    }

    // Autoteste: desenha a janela em um arquivo, sem mostrá-la.
    public static void Save(string path, bool busy, int open, params string[] gpus)
    {
        using var form = new StartMenu(new Rectangle(0, 0, 1920, 1080), () => default,
            [gpus, Resolution.List(new Size(2560, 1600))], [0, 2], 1);
        if (open == 2) form.state.SetRadio(1);
        else if (open >= 0) form.state.OpenList(open);
        if (busy) form.starting.Start();
        using var image = new Bitmap(form.Width, form.Height);
        form.DrawToBitmap(image, new Rectangle(Point.Empty, form.Size));
        image.Save(path);
    }
}