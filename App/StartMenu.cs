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
    readonly Rectangle play, close, list;
    readonly IReadOnlyList<string> gpus;
    readonly MenuState state;
    readonly float scale;
    Point mouse = new(-1, -1);
    Thread? thread;

    public int SelectedGpu => state.Selected;

    StartMenu(Rectangle area, Func<PromptInput> read, IReadOnlyList<string> gpus, int selected)
    {
        this.read = read;
        this.gpus = gpus;
        state = new MenuState(gpus.Count, selected);
        scale = Math.Clamp(area.Height / 1080f, 0.6f, 3f);
        Text = "Battle Pod";
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        DoubleBuffered = true;
        BackColor = Theme.Background;
        Size = new Size(S(760), S(540));
        Location = new Point(area.X + (area.Width - Width) / 2, area.Y + (area.Height - Height) / 2);
        list = new Rectangle(S(120), S(228), S(520), S(60));
        play = new Rectangle(S(200), S(336), S(360), S(92));
        close = new Rectangle(Width - S(60), S(12), S(48), S(48));
        timer.Tick += (_, _) => Poll();
        MouseMove += (_, e) =>
        {
            if (e.Location == mouse) return; // O Windows repete o aviso com o mouse parado; não pode desfazer a escolha do controle
            mouse = e.Location;
            int item = ItemAt(e.Location);
            if (item >= 0 && item != state.Highlight) { state.Hover(item); Invalidate(); }
            bool active = !starting.IsRunning && (item >= 0 || close.Contains(e.Location) || (state.CanChoose && list.Contains(e.Location)) ||
                (!state.Open && play.Contains(e.Location)));
            Cursor = active ? Cursors.Hand : Cursors.Default;
        };
        MouseClick += (_, e) =>
        {
            if (starting.IsRunning) return;
            if (state.Open)
            {
                if (ItemAt(e.Location) is int item and >= 0) state.Choose(item); else state.CloseList();
                Invalidate();
            }
            else if (list.Contains(e.Location)) { state.OpenList(); Invalidate(); }
            else if (play.Contains(e.Location)) Begin();
            else if (close.Contains(e.Location)) Close();
        };
        FormClosed += (_, _) => choice.TrySetResult(false);
    }

    int S(int value) => (int)Math.Round(value * scale);

    Rectangle Item(int index) => new(list.X, list.Bottom + index * S(56), list.Width, S(56));

    int ItemAt(Point point)
    {
        for (int i = 0; state.Open && i < gpus.Count; i++) if (Item(i).Contains(point)) return i;
        return -1;
    }

    protected override void OnShown(EventArgs e) { base.OnShown(e); Activate(); timer.Start(); }

    void Poll()
    {
        if (starting.IsRunning) { WaitForGame(); return; }
        if (ActiveForm != this) { state.Forget(); return; }
        var shown = (state.Open, state.OnList, state.Highlight, state.Selected);
        var action = state.Update(read());
        if (action == MenuAction.Close) Close();
        else if (action == MenuAction.Start) Begin();
        else if (shown != (state.Open, state.OnList, state.Highlight, state.Selected)) Invalidate();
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
        g.DrawString("PLACA DE VÍDEO", hint, muted, new RectangleF(list.X, S(194), list.Width, S(32)), center);
        using var option = Theme.Font(23 * scale);
        using var left = new StringFormat(StringFormatFlags.NoWrap)
            { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter };
        void Row(Rectangle box, string text, bool marked)
        {
            g.FillRectangle(marked ? accent : panel, box);
            g.DrawString(text, option, marked ? Brushes.Black : Brushes.White,
                new RectangleF(box.X + S(20), box.Y, box.Width - S(70), box.Height), left);
        }
        bool onList = state.OnList && !state.Open && !busy;
        Row(list, gpus.Count > 0 ? gpus[state.Selected] : "Padrão do Windows", onList);
        if (state.CanChoose && !busy)
            g.DrawString(state.Open ? "▲" : "▼", hint, onList ? Brushes.Black : accent,
                new RectangleF(list.Right - S(56), list.Y, S(48), list.Height), center);
        bool onPlay = !busy && !state.OnList;
        g.FillRectangle(onPlay ? accent : panel, play);
        g.DrawString(busy ? "Iniciando..." : "Iniciar jogo", label, onPlay ? Brushes.Black : Brushes.White, play, center);
        if (busy) return;
        g.DrawString("×", label, muted, close, center);
        string keys = state.Open ? "▲ ▼ escolher     Enter / A confirmar     Esc / B voltar"
            : state.CanChoose ? "▲ ▼ mover     Enter / A selecionar     Esc / B fechar" : "Enter / A iniciar     Esc / B fechar";
        g.DrawString(keys, hint, muted, new RectangleF(0, S(462), Width, S(44)), center);
        if (!state.Open) return;
        for (int i = 0; i < gpus.Count; i++) Row(Item(i), gpus[i], i == state.Highlight);
        g.DrawRectangle(border, list.X, list.Bottom, list.Width, gpus.Count * S(56));
    }

    protected override void Dispose(bool disposing) { if (disposing) timer.Dispose(); base.Dispose(disposing); }

    // Retorna quando o usuário inicia o jogo (a janela continua aberta) ou null se ele fechar o menu.
    public static StartMenu? Ask(Func<PromptInput> read, IReadOnlyList<string> gpus, int selected)
    {
        var ready = new TaskCompletionSource<StartMenu>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            StartMenu? form = null;
            try
            {
                form = new StartMenu(Screen.PrimaryScreen!.WorkingArea, read, gpus, selected);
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
    public static void Save(string path, bool busy, bool open, params string[] gpus)
    {
        using var form = new StartMenu(new Rectangle(0, 0, 1920, 1080), () => default, gpus, 0);
        if (open) form.state.OpenList();
        if (busy) form.starting.Start();
        using var image = new Bitmap(form.Width, form.Height);
        form.DrawToBitmap(image, new Rectangle(Point.Empty, form.Size));
        image.Save(path);
    }
}