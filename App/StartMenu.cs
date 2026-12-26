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
    readonly Rectangle play, close;
    readonly float scale;
    PromptInput previous = new(true, true, true, true); // Só aceita um comando depois de vê-lo solto
    Thread? thread;

    StartMenu(Rectangle area, Func<PromptInput> read)
    {
        this.read = read;
        scale = Math.Clamp(area.Height / 1080f, 0.6f, 3f);
        Text = "Battle Pod";
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        DoubleBuffered = true;
        BackColor = Theme.Background;
        Size = new Size(S(760), S(440));
        Location = new Point(area.X + (area.Width - Width) / 2, area.Y + (area.Height - Height) / 2);
        play = new Rectangle(S(200), S(230), S(360), S(92));
        close = new Rectangle(Width - S(60), S(12), S(48), S(48));
        timer.Tick += (_, _) => Poll();
        MouseMove += (_, e) => Cursor = !starting.IsRunning && (play.Contains(e.Location) || close.Contains(e.Location)) ? Cursors.Hand : Cursors.Default;
        MouseClick += (_, e) =>
        {
            if (starting.IsRunning) return;
            if (play.Contains(e.Location)) Begin();
            else if (close.Contains(e.Location)) Close();
        };
        FormClosed += (_, _) => choice.TrySetResult(false);
    }

    int S(int value) => (int)Math.Round(value * scale);

    protected override void OnShown(EventArgs e) { base.OnShown(e); Activate(); timer.Start(); }

    void Poll()
    {
        if (starting.IsRunning) { WaitForGame(); return; }
        if (ActiveForm != this) { previous = new(true, true, true, true); return; }
        var now = read();
        var before = previous;
        previous = now;
        if (now.Cancel && !before.Cancel) Close();
        else if (now.Confirm && !before.Confirm) Begin();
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
        g.FillRectangle(busy ? panel : accent, play);
        g.DrawString(busy ? "Iniciando..." : "Iniciar jogo", label, busy ? Brushes.White : Brushes.Black, play, center);
        if (busy) return;
        g.DrawString("×", label, muted, close, center);
        g.DrawString("Enter / A iniciar     Esc / B fechar", hint, muted, new RectangleF(0, S(362), Width, S(44)), center);
    }

    protected override void Dispose(bool disposing) { if (disposing) timer.Dispose(); base.Dispose(disposing); }

    // Retorna quando o usuário inicia o jogo (a janela continua aberta) ou null se ele fechar o menu.
    public static StartMenu? Ask(Func<PromptInput> read)
    {
        var ready = new TaskCompletionSource<StartMenu>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            StartMenu? form = null;
            try
            {
                form = new StartMenu(Screen.PrimaryScreen!.WorkingArea, read);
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
    public static void Save(string path, bool busy)
    {
        using var form = new StartMenu(new Rectangle(0, 0, 1920, 1080), () => default);
        if (busy) form.starting.Start();
        using var image = new Bitmap(form.Width, form.Height);
        form.DrawToBitmap(image, new Rectangle(Point.Empty, form.Size));
        image.Save(path);
    }
}