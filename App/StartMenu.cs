using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// Tela inicial. Depois de iniciar, fica em "Iniciando..." até a janela do jogo aparecer.
sealed class StartMenu : Form
{
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr window);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);

    // Logotipo embutido no programa.
    static readonly Image logo = Image.FromStream(typeof(StartMenu).Assembly.GetManifestResourceStream("BattlePod.png")!);
    readonly Func<PromptInput> read;
    readonly System.Windows.Forms.Timer timer = new() { Interval = 30 };
    readonly TaskCompletionSource<bool> choice = new(TaskCreationOptions.RunContinuationsAsynchronously);
    readonly Stopwatch starting = new();
    readonly Rectangle play, close;
    readonly MenuState state;
    readonly float scale;
    Point mouse = new(-1, -1);
    int dragging = -1; // Volume sendo arrastado com o mouse
    Thread? thread;

    StartMenu(Rectangle area, Func<PromptInput> read, MenuPage[] pages)
    {
        this.read = read;
        state = new MenuState(pages);
        scale = Math.Clamp(area.Height / 1080f, 0.6f, 3f);
        Text = "Battle Pod";
        Icon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!);
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        DoubleBuffered = true;
        BackColor = Theme.Background;
        Size = new Size(S(760), S(890));
        Location = new Point(area.X + (area.Width - Width) / 2, area.Y + (area.Height - Height) / 2);
        play = new Rectangle(S(200), S(636), S(360), S(84));
        close = new Rectangle(Width - S(60), S(12), S(48), S(48));
        timer.Tick += (_, _) => Poll();
        MouseMove += (_, e) =>
        {
            if (e.Location == mouse) return; // O Windows repete o aviso com o mouse parado; não pode desfazer a escolha do controle
            mouse = e.Location;
            if (dragging >= 0) { Slide(dragging, e.X); return; }
            int item = OptionAt(e.Location);
            if (item >= 0 && item != state.Highlight) { state.Hover(item); Invalidate(); }
            bool active = !starting.IsRunning && (item >= 0 || close.Contains(e.Location) || (state.Open < 0 &&
                (TabAt(e.Location) >= 0 || play.Contains(e.Location) || (ItemAt(e.Location) is int at and >= 0 &&
                    (state.Items[at].Kind == MenuKind.Radio ? RadioAt(at, e.Location) >= 0 : state.Items[at].CanChoose)))));
            Cursor = active ? Cursors.Hand : Cursors.Default;
        };
        MouseDown += (_, e) =>
        {
            if (starting.IsRunning || state.Open >= 0 || e.Button != MouseButtons.Left) return;
            if (ItemAt(e.Location) is int item and >= 0 && state.Items[item].Kind == MenuKind.Slider) { dragging = item; Slide(item, e.X); }
        };
        MouseUp += (_, _) => dragging = -1;
        MouseClick += (_, e) =>
        {
            if (starting.IsRunning) return;
            if (state.Capture >= 0) state.CancelCapture();
            else if (state.Open >= 0)
            {
                if (OptionAt(e.Location) is int option and >= 0) state.Choose(option); else state.CloseList();
            }
            else if (TabAt(e.Location) is int tab and >= 0) state.ShowPage(tab);
            else if (play.Contains(e.Location)) { Begin(); return; }
            else if (close.Contains(e.Location)) { Close(); return; }
            else if (ItemAt(e.Location) is int item and >= 0)
            {
                if (state.Items[item].Kind == MenuKind.List) state.OpenList(item);
                else if (state.Items[item].Kind >= MenuKind.Button) state.Activate(item);
                else if (RadioAt(item, e.Location) is int mark and >= 0) state.Set(item, mark);
            }
            Invalidate();
        };
        FormClosed += (_, _) => choice.TrySetResult(false);
    }

    int S(int value) => (int)Math.Round(value * scale);

    Rectangle Tab(int index) => new(S(40) + index * S(680) / state.Pages.Count, S(184), S(680) / state.Pages.Count, S(54));
    Rectangle Box(int item)
    {
        if (state.Pages[state.Page].Compact)
        {
            bool header = state.Pages[state.Page].Header;
            if (header && item == 0) return new(S(300), S(248), S(420), S(40));
            int list = header ? 310 : 262, row = Math.Min(44, (612 - list) / (state.Items.Length - (header ? 1 : 0))); // Mais itens, linhas mais baixas
            return new(S(120), S(list + row * (header ? item - 1 : item)), S(520), S(row - 5));
        }
        // As chaves vêm depois dos outros itens, em linhas mais baixas, porque não têm título em cima.
        int first = Array.FindIndex(state.Items, other => other.Kind == MenuKind.Switch);
        if (first >= 0 && item >= first) return new(S(120), S(266 + 84 * first + 50 * (item - first)), S(520), S(42));
        var (top, step, height) = first >= 0 ? (284, 84, 50) : (288, 88, 52);
        bool wide = state.Items[item].Kind == MenuKind.Radio;
        return new(S(wide ? 40 : 120), S(top + step * item), S(wide ? 680 : 520), S(height));
    }
    // Opção da lista aberta
    Rectangle Option(int index) { var box = Box(state.Open); return new(box.X, box.Bottom + index * S(44), box.Width, S(44)); }
    // Os nomes mudam de tamanho com o idioma: cada opção ocupa o seu texto e divide a sobra por igual.
    Rectangle Radio(int item, int index)
    {
        var box = Box(item);
        using var font = Theme.Font(23 * scale);
        int[] widths = [.. state.Items[item].Options.Select(name => TextRenderer.MeasureText(name, font).Width + S(32))];
        int spare = (box.Width - widths.Sum()) / widths.Length;
        return new(box.X + widths.Take(index).Sum() + index * spare, box.Y, widths[index] + spare, box.Height);
    }
    Rectangle Track(int item) { var box = Box(item); return new(box.X + S(24), box.Y + box.Height / 2 - S(4), box.Width - S(110), S(8)); }

    int TabAt(Point point) => Enumerable.Range(0, state.Pages.Count).FirstOrDefault(i => Tab(i).Contains(point), -1);
    int ItemAt(Point point) => Enumerable.Range(0, state.Items.Length).FirstOrDefault(i => Box(i).Contains(point), -1);
    int RadioAt(int item, Point point) => state.Items[item].Kind != MenuKind.Radio ? -1
        : Enumerable.Range(0, state.Items[item].Options.Count).FirstOrDefault(i => Radio(item, i).Contains(point), -1);
    int OptionAt(Point point) => state.Open < 0 ? -1
        : Enumerable.Range(0, state.Items[state.Open].Options.Count).FirstOrDefault(i => Option(i).Contains(point), -1);

    void Slide(int item, int x)
    {
        var track = Track(item);
        state.Set(item, (int)Math.Round((x - track.X) * (state.Items[item].Options.Count - 1f) / track.Width));
        Invalidate();
    }

    protected override void OnShown(EventArgs e) { base.OnShown(e); Activate(); InstallWindow.Finish(); timer.Start(); }

    void Poll()
    {
        if (starting.IsRunning) { WaitForGame(); return; }
        if (ActiveForm != this) { state.Forget(); return; }
        var shown = state.View;
        var action = state.Update(read());
        if (action == MenuAction.Close) Close();
        else if (action == MenuAction.Start) Begin();
        else if (shown != state.View) Invalidate();
    }

    void Begin()
    {
        starting.Start();
        timer.Interval = 100;
        dragging = -1;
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
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        bool busy = starting.IsRunning;
        using var accent = new SolidBrush(Theme.Accent);
        using var panel = new SolidBrush(Theme.Panel);
        using var muted = new SolidBrush(Theme.Muted);
        using var border = new Pen(accent, Math.Max(2, S(3)));
        using var line = new Pen(panel, Math.Max(1, S(2)));
        using var label = Theme.Font(32 * scale);
        using var option = Theme.Font(23 * scale);
        using var hint = Theme.Font(20 * scale, strong: false);
        using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        using var left = new StringFormat(StringFormatFlags.NoWrap)
            { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter };
        using var right = new StringFormat(StringFormatFlags.NoWrap) { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter };
        g.DrawRectangle(border, S(2), S(2), Width - S(5), Height - S(5));
        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
        int logoWidth = S(148) * logo.Width / logo.Height;
        g.DrawImage(logo, (Width - logoWidth) / 2, S(22), logoWidth, S(148));

        Theme.DrawVersion(g, scale);

        // Seções: a atual fica sublinhada; com o foco nelas, preenchida.
        bool onTabs = state.Focus == MenuState.Tabs && !busy;
        g.DrawLine(line, S(40), Tab(0).Bottom, S(720), Tab(0).Bottom);
        for (int i = 0; i < state.Pages.Count; i++)
        {
            var tab = Tab(i);
            bool current = i == state.Page;
            if (current && onTabs) g.FillRectangle(accent, tab);
            else if (current) g.FillRectangle(busy ? muted : accent, tab.X, tab.Bottom - S(4), tab.Width, S(5));
            g.DrawString(state.Pages[i].Title, option, current && onTabs ? Brushes.Black : current && !busy ? accent : muted, tab, center);
        }

        using var tight = Theme.Font(20 * scale);
        var rowFont = state.Pages[state.Page].Compact ? tight : option;
        void Row(Rectangle box, string text, bool marked)
        {
            g.FillRectangle(marked ? accent : panel, box);
            g.DrawString(text, rowFont, marked ? Brushes.Black : Brushes.White,
                new RectangleF(box.X + S(20), box.Y, box.Width - S(70), box.Height), left);
        }
        for (int i = 0; i < state.Items.Length; i++)
        {
            var item = state.Items[i];
            var box = Box(i);
            bool focused = state.Focus == i && state.Open < 0 && !busy;
            if (i == 0 && state.Pages[state.Page].Header)
            {
                g.DrawString(item.Title, hint, muted, new RectangleF(S(40), box.Y, box.X - S(50), box.Height), left);
                Row(box, item.Options[item.Selected], focused);
                if (!busy) g.DrawString(state.Open == i ? "▲" : "▼", hint, focused ? Brushes.Black : accent, new RectangleF(box.Right - S(56), box.Y, S(48), box.Height), center);
                g.DrawLine(line, S(40), S(299), S(720), S(299)); // Separa o tipo de controle do mapeamento
                continue;
            }
            if (item.Kind == MenuKind.Switch)
            {
                bool on = item.Selected == 0;
                var track = new Rectangle(box.Right - S(68), box.Y + (box.Height - S(26)) / 2, S(52), S(26));
                g.FillRectangle(panel, box);
                g.DrawString(item.Title, option, Brushes.White, new RectangleF(box.X + S(20), box.Y, box.Width - S(100), box.Height), left);
                g.DrawString(item.Options[item.Selected], hint, on && !busy ? accent : muted, new RectangleF(box.X, box.Y, track.X - S(10) - box.X, box.Height), right);
                using var shape = new System.Drawing.Drawing2D.GraphicsPath();
                shape.AddArc(track.X, track.Y, track.Height, track.Height, 90, 180);
                shape.AddArc(track.Right - track.Height, track.Y, track.Height, track.Height, 270, 180);
                shape.CloseFigure();
                using var back = new SolidBrush(on ? busy ? Theme.Muted : Theme.Accent : Theme.Background);
                g.FillPath(back, shape);
                if (!on) { using var ring = new Pen(muted, S(2)); g.DrawPath(ring, shape); }
                int knob = track.Height - S(8);
                using var ball = new SolidBrush(on ? Theme.Background : Theme.Muted);
                g.FillEllipse(ball, on ? track.Right - S(4) - knob : track.X + S(4), track.Y + S(4), knob, knob);
                if (focused) g.DrawRectangle(border, box);
                continue;
            }
            if (item.Kind >= MenuKind.Button)
            {
                Row(box, item.Title, focused);
                string value = state.Capture == i ? item.Prompt?.Invoke() ?? Texts.PressButton : item.Kind == MenuKind.Command ? "" : item.Options[item.Selected];
                // Nomes de aparelho podem ser longos: o valor só ocupa o que sobra do título
                float used = S(30) + g.MeasureString(item.Title, rowFont).Width;
                g.DrawString(value, rowFont, focused ? Brushes.Black : busy ? muted : accent, new RectangleF(box.X + used, box.Y, box.Width - S(16) - used, box.Height), right);
                continue;
            }
            g.DrawString(item.Title, hint, muted, new RectangleF(0, box.Y - S(34), Width, S(32)), center);
            if (item.Kind == MenuKind.List)
            {
                Row(box, item.Options.Count > 0 ? item.Options[item.Selected] : Texts.WindowsDefault, focused);
                if (item.CanChoose && !busy)
                    g.DrawString(state.Open == i ? "▲" : "▼", hint, focused ? Brushes.Black : accent,
                        new RectangleF(box.Right - S(56), box.Y, S(48), box.Height), center);
            }
            else if (item.Kind == MenuKind.Slider)
            {
                var track = Track(i);
                float at = track.X + track.Width * item.Selected / (item.Options.Count - 1f);
                g.FillRectangle(panel, box);
                g.FillRectangle(muted, track);
                g.FillRectangle(busy ? muted : accent, track.X, track.Y, at - track.X, track.Height);
                g.FillEllipse(busy ? muted : focused ? accent : Brushes.White, at - S(11), box.Y + box.Height / 2f - S(11), S(22), S(22));
                g.DrawString(item.Options[item.Selected], option, focused ? accent : Brushes.White,
                    new RectangleF(box.Right - S(72), box.Y, S(64), box.Height), center);
                if (focused) g.DrawRectangle(border, box);
            }
            else
            {
                for (int k = 0; k < item.Options.Count; k++)
                {
                    // Bolinha e texto centralizados no espaço da opção.
                    var area = Radio(i, k);
                    float dot = S(22), gap = S(10), textWidth = g.MeasureString(item.Options[k], option).Width;
                    float x = area.X + (area.Width - dot - gap - textWidth) / 2, y = area.Y + (area.Height - dot) / 2f;
                    bool marked = k == item.Selected;
                    using var ring = new Pen(marked && !busy ? Theme.Accent : Theme.Muted, S(2));
                    g.DrawEllipse(ring, x, y, dot, dot);
                    if (marked) g.FillEllipse(busy ? muted : accent, x + S(6), y + S(6), dot - S(12), dot - S(12));
                    g.DrawString(item.Options[k], option, marked && focused ? accent : Brushes.White,
                        new RectangleF(x + dot + gap, area.Y, textWidth + S(4), area.Height), left);
                }
                if (focused) g.DrawRectangle(border, box);
            }
        }

        // Separa os itens da seção do botão, que vale para todas.
        g.DrawLine(line, S(40), S(620), S(720), S(620));
        bool onPlay = !busy && state.Focus == state.Play;
        g.FillRectangle(onPlay ? accent : panel, play);
        g.DrawString(busy ? Texts.Starting : Texts.Start, label, onPlay ? Brushes.Black : Brushes.White, play, center);
        using var small = Theme.Font(15 * scale, strong: false);
        for (int i = 0; i < Texts.Legal.Length; i++)
            g.DrawString(Texts.Legal[i], small, muted, new RectangleF(0, S(826 + 22 * i), Width, S(22)), center);
        if (busy) return;
        g.DrawString("×", label, muted, close, center);
        string keys = state.Capture >= 0 ? state.Items[state.Capture].Kind == MenuKind.Input ? Texts.HotasHint : Texts.CaptureHint : state.Open >= 0 ? Texts.ListHint
            : onTabs ? Texts.TabsHint
            : state.Current is { Kind: MenuKind.Radio or MenuKind.Slider or MenuKind.Toggle or MenuKind.Switch } ? Texts.AdjustHint
            : Texts.ItemHint;
        g.DrawString(keys, hint, muted, new RectangleF(0, S(740), Width, S(36)), center);
        if (state.Capture < 0) g.DrawString(Texts.AnywhereHint, hint, muted, new RectangleF(0, S(778), Width, S(36)), center);
        if (state.Open < 0) return;
        var options = state.Items[state.Open].Options;
        for (int i = 0; i < options.Count; i++) Row(Option(i), options[i], i == state.Highlight);
        g.DrawRectangle(border, Option(0).X, Option(0).Y, Option(0).Width, options.Count * S(44));
    }

    protected override void Dispose(bool disposing) { if (disposing) timer.Dispose(); base.Dispose(disposing); }

    // As escolhas ficam nos próprios itens. Retorna quando o usuário inicia o jogo (a janela continua aberta) ou null se ele fechar o menu.
    public static StartMenu? Ask(Func<PromptInput> read, params MenuPage[] pages)
    {
        var ready = new TaskCompletionSource<StartMenu>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            StartMenu? form = null;
            try
            {
                form = new StartMenu(Screen.PrimaryScreen!.WorkingArea, read, pages);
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
    public static void Save(string path, MenuPage[] pages, Action<MenuState>? prepare = null, bool busy = false)
    {
        using var form = new StartMenu(new Rectangle(0, 0, 1920, 1080), () => default, pages);
        prepare?.Invoke(form.state);
        if (busy) form.starting.Start();
        using var image = new Bitmap(form.Width, form.Height);
        form.DrawToBitmap(image, new Rectangle(Point.Empty, form.Size));
        image.Save(path);
    }
}
