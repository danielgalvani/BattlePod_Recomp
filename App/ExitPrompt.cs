using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

readonly record struct PromptInput(bool Confirm = false, bool Cancel = false, bool Left = false, bool Right = false,
    bool Up = false, bool Down = false);

// Só aceita um comando depois de vê-lo solto: o Esc que abriu a pergunta não a cancela.
sealed class PromptDecision
{
    PromptInput previous = new(true, true, true, true);
    // Começa em Continuar, para um toque acidental não fechar o jogo.
    public bool LeaveSelected { get; set; }

    public bool? Update(PromptInput now)
    {
        var before = previous;
        previous = now;
        if (now.Cancel && !before.Cancel) return false; // Na dúvida, continua no jogo
        bool left = now.Left && !before.Left, right = now.Right && !before.Right;
        if (left != right) LeaveSelected = left; // Sair fica à esquerda
        return now.Confirm && !before.Confirm ? LeaveSelected : null;
    }
}
// Janela por cima do jogo que nunca recebe o foco.
sealed class ExitPrompt : Form
{
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr window, out Bounds4 rect);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int w, int h, uint flags);
    [StructLayout(LayoutKind.Sequential)] struct Bounds4 { public int Left, Top, Right, Bottom; }

    readonly PromptDecision decision = new();
    readonly Func<PromptInput> read;
    readonly Func<bool?> external;
    readonly Stopwatch open = Stopwatch.StartNew();
    readonly System.Windows.Forms.Timer timer = new() { Interval = 30 };
    readonly Rectangle yes, no;
    readonly float scale;
    bool? result;
    string reason = "";

    protected override bool ShowWithoutActivation => true;
    protected override CreateParams CreateParams
    {
        // WS_EX_TOPMOST | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE
        get { var p = base.CreateParams; p.ExStyle |= 0x08000088; return p; }
    }

    ExitPrompt(Rectangle area, Func<PromptInput> read, Func<bool?> external)
    {
        this.read = read;
        this.external = external;
        scale = Math.Clamp(area.Height / 1080f, 0.6f, 3f);
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        DoubleBuffered = true;
        BackColor = Theme.Background;
        Size = new Size(S(680), S(290));
        Location = new Point(area.X + (area.Width - Width) / 2, area.Y + (area.Height - Height) / 2);
        yes = new Rectangle(S(40), S(128), S(290), S(84));
        no = new Rectangle(S(350), S(128), S(290), S(84));
        timer.Tick += (_, _) => Poll();
        MouseClick += (_, e) => { if (yes.Contains(e.Location)) Finish(true, "clique"); else if (no.Contains(e.Location)) Finish(false, "clique"); };
    }

    int S(int value) => (int)Math.Round(value * scale);

    protected override void OnShown(EventArgs e) { base.OnShown(e); timer.Start(); }

    void Poll()
    {
        SetWindowPos(Handle, -1, 0, 0, 0, 0, 0x13); // TOPMOST sem mover, redimensionar ou ativar
        if (external() is bool forced) { Finish(forced, forced ? "--close" : "jogo perdeu o foco"); return; }
        bool selected = decision.LeaveSelected;
        var now = read();
        if (decision.Update(now) is bool choice) Finish(choice, now.Cancel ? "Esc/B" : "Enter/A");
        else if (selected != decision.LeaveSelected) { open.Restart(); Invalidate(); }
        else if (open.Elapsed.TotalSeconds > 20) Finish(false, "20 s sem resposta");
    }

    void Finish(bool value, string why)
    {
        if (result != null) return;
        result = value;
        reason = why;
        timer.Stop();
        Close();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        using var accent = new SolidBrush(Theme.Accent);
        using var border = new Pen(accent, Math.Max(2, S(3)));
        g.DrawRectangle(border, S(2), S(2), Width - S(5), Height - S(5));
        using var title = Theme.Font(38 * scale);
        using var label = Theme.Font(28 * scale);
        using var hint = Theme.Font(20 * scale, strong: false);
        using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString("Deseja sair do jogo?", title, Brushes.White, new RectangleF(0, S(20), Width, S(84)), center);
        using var panel = new SolidBrush(Theme.Panel);
        void Option(Rectangle box, string text, bool selected)
        {
            g.FillRectangle(selected ? accent : panel, box);
            g.DrawString(text, label, selected ? Brushes.Black : Brushes.White, box, center);
        }
        Option(yes, "Sair", decision.LeaveSelected);
        Option(no, "Continuar", !decision.LeaveSelected);
        using var muted = new SolidBrush(Theme.Muted);
        g.DrawString("◄ ► escolher     Enter / A confirmar     Esc / B voltar", hint, muted,
            new RectangleF(0, S(226), Width, S(44)), center);
    }

    protected override void Dispose(bool disposing) { if (disposing) timer.Dispose(); base.Dispose(disposing); }

    public static (bool Leave, string Reason) Ask(IntPtr game, Func<PromptInput> read, Func<bool?> external)
    {
        (bool, string) answer = default;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                var area = GetWindowRect(game, out var r) && r.Right - r.Left > 200 && r.Bottom - r.Top > 200
                    ? Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom) : Screen.PrimaryScreen!.Bounds;
                using var form = new ExitPrompt(area, read, external);
                Application.Run(form);
                answer = (form.result == true, form.reason);
            }
            catch (Exception ex) { failure = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (failure != null) throw new InvalidOperationException("Pergunta de saída", failure);
        return answer;
    }

    // Autoteste: desenha a janela em um arquivo, sem mostrá-la.
    public static void Save(string path, bool leaveSelected)
    {
        using var form = new ExitPrompt(new Rectangle(0, 0, 1920, 1080), () => default, () => null);
        form.decision.LeaveSelected = leaveSelected;
        using var image = new Bitmap(form.Width, form.Height);
        form.DrawToBitmap(image, new Rectangle(Point.Empty, form.Size));
        image.Save(path);
    }
}
