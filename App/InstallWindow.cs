using System.Drawing;
using System.Windows.Forms;

// Aparece quando a pasta do BattlePod.exe ainda não tem o jogo: recebe o zip ou a pasta e copia os arquivos.
sealed class InstallWindow : Form
{
    // Botão com as cores do menu. O padrão do Windows não combina com o fundo escuro.
    sealed class ThemeButton : Button
    {
        protected override void OnPaint(PaintEventArgs e)
        {
            bool marked = Enabled && (Focused || ClientRectangle.Contains(PointToClient(MousePosition)));
            using var back = new SolidBrush(marked ? Theme.Accent : Theme.Panel);
            using var text = new SolidBrush(marked ? Color.Black : Enabled ? Color.White : Color.FromArgb(110, 116, 130));
            using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            e.Graphics.FillRectangle(back, ClientRectangle);
            e.Graphics.DrawString(Text, Font, text, ClientRectangle, center);
        }
    }

    static readonly Image logo = Image.FromStream(typeof(InstallWindow).Assembly.GetManifestResourceStream("BattlePod.png")!);
    static readonly TaskCompletionSource<bool> result = new(TaskCreationOptions.RunContinuationsAsynchronously);
    static InstallWindow? current;
    readonly string root;
    readonly float scale;
    readonly TextBox path = new();
    readonly ThemeButton language = new(), zip = new(), folder = new(), install = new(), close = new();
    readonly System.Windows.Forms.Timer check = new() { Interval = 400 }, refresh = new() { Interval = 100 };
    string[] missing = GamePackage.MissingComponents();
    Func<string> status = () => "";
    bool failed, closing, finished;
    CancellationTokenSource? copying;
    int checks;
    long done, total;

    InstallWindow(Rectangle area, string root)
    {
        this.root = root;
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

        path.BackColor = Theme.Panel;
        path.ForeColor = Color.White;
        path.BorderStyle = BorderStyle.FixedSingle;
        path.Font = Theme.Font(22 * scale, strong: false);
        path.SetBounds(S(40), S(442), S(680), S(38));
        path.TextChanged += (_, _) => { checks++; install.Enabled = false; Say(() => ""); check.Stop(); check.Start(); };
        Place(zip, S(40), S(494), S(334), S(52), 23, PickZip);
        Place(folder, S(386), S(494), S(334), S(52), 23, PickFolder);
        Place(install, S(200), S(716), S(360), S(84), 32, () => { if (finished) result.TrySetResult(true); else if (copying == null) _ = Install(); else copying.Cancel(); });
        Place(language, S(120), S(208), S(520), S(46), 23, ShowLanguages);
        Place(close, Width - S(60), S(12), S(48), S(48), 30, Close);
        Controls.AddRange([path, zip, folder, install, language, close]);
        install.Enabled = false;
        check.Tick += (_, _) => { check.Stop(); _ = Check(); };
        refresh.Tick += (_, _) => Invalidate();

        AllowDrop = true;
        DragEnter += (_, e) => e.Effect = copying == null && Dropped(e) != null ? DragDropEffects.Copy : DragDropEffects.None;
        DragDrop += (_, e) => { if (Dropped(e) is string file) path.Text = file; };
        FormClosing += (_, e) =>
        {
            if (copying == null) return;
            e.Cancel = closing = true; // Fecha depois de desfazer a cópia
            copying.Cancel();
        };
        Translate();
    }

    int S(int value) => (int)Math.Round(value * scale);

    void Place(Button button, int x, int y, int width, int height, int font, Action click)
    {
        button.SetBounds(x, y, width, height);
        button.Font = Theme.Font(font * scale);
        button.Cursor = Cursors.Hand;
        button.Click += (_, _) => click();
    }

    static string? Dropped(DragEventArgs e) => e.Data?.GetData(DataFormats.FileDrop) is string[] { Length: 1 } files ? files[0] : null;

    void Translate()
    {
        language.Text = Texts.Languages[Texts.Language] + "  ▼";
        zip.Text = Texts.PickZip;
        folder.Text = Texts.PickFolder;
        install.Text = finished ? Texts.OpenMenu : copying == null ? Texts.Install : Texts.Cancel;
        close.Text = "×";
        path.PlaceholderText = Texts.PathHint;
        Invalidate();
    }

    void ShowLanguages()
    {
        var menu = new ContextMenuStrip { Font = language.Font };
        for (int i = 0; i < Texts.Languages.Length; i++)
        {
            int index = i;
            menu.Items.Add(Texts.Languages[i], null, (_, _) => { Texts.Language = index; Translate(); });
        }
        menu.Show(language, 0, language.Height);
    }

    void PickZip()
    {
        using var dialog = new OpenFileDialog { Filter = "ZIP (*.zip)|*.zip", Title = Texts.PickZip };
        if (dialog.ShowDialog(this) == DialogResult.OK) path.Text = dialog.FileName;
    }

    void PickFolder()
    {
        using var dialog = new FolderBrowserDialog { Description = Texts.PickFolder, UseDescriptionForTitle = true };
        if (dialog.ShowDialog(this) == DialogResult.OK) path.Text = dialog.SelectedPath;
    }

    string Source => path.Text.Trim().Trim('"');

    // O texto é uma função para acompanhar a troca de idioma.
    void Say(Func<string> text, bool error = false) { status = text; failed = error; Invalidate(); }

    async Task Check()
    {
        string source = Source;
        int number = ++checks;
        if (source == "") return;
        Say(() => Texts.Checking);
        try
        {
            var found = await Task.Run(() =>
            {
                using var package = GamePackage.Open(source, root);
                return package == null ? default((int Count, long Size, string? Version)?) : (package.Count, package.Size, package.Version);
            });
            if (number != checks) return; // O caminho mudou enquanto isso
            if (found is var (count, size, version)) Say(() => Texts.Found(version, count, size)); else Say(() => Texts.NotFound, error: true);
            install.Enabled = found != null;
            if (found != null) { path.Select(path.TextLength, 0); install.Focus(); } // Mostra o fim do caminho, com o nome do arquivo
        }
        catch (Exception ex) { if (number == checks) Say(() => ex.Message, error: true); }
    }

    async Task Install()
    {
        string source = Source;
        copying = new CancellationTokenSource();
        var cancel = copying.Token;
        done = 0; total = 1;
        path.Enabled = zip.Enabled = folder.Enabled = language.Enabled = false;
        Say(() => Texts.Copying((int)(100 * Interlocked.Read(ref done) / total)));
        Translate();
        refresh.Start();
        try
        {
            await Task.Run(() =>
            {
                using var package = GamePackage.Open(source, root) ?? throw new InvalidDataException(Texts.NotFound);
                total = Math.Max(1, package.Size);
                package.CopyTo(root, bytes => Interlocked.Exchange(ref done, bytes), cancel);
            });
            copying.Dispose();
            copying = null;
            refresh.Stop();
            Finished();
            return;
        }
        catch (OperationCanceledException) { Say(() => Texts.Cancelled); }
        catch (Exception ex) { Say(() => ex.Message, error: true); }
        refresh.Stop();
        copying.Dispose();
        copying = null;
        if (closing) { Close(); return; }
        path.Enabled = zip.Enabled = folder.Enabled = language.Enabled = true;
        Translate();
    }

    // Só informa que a origem pode ser apagada: isso fica a cargo do usuário.
    void Finished()
    {
        finished = true;
        path.Visible = zip.Visible = folder.Visible = false;
        language.Enabled = true;
        Translate();
        install.Focus();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
        using var accent = new SolidBrush(Theme.Accent);
        using var panel = new SolidBrush(Theme.Panel);
        using var muted = new SolidBrush(Theme.Muted);
        using var warning = new SolidBrush(Color.FromArgb(255, 128, 110));
        using var border = new Pen(accent, Math.Max(2, S(3)));
        using var title = Theme.Font(26 * scale);
        using var text = Theme.Font(20 * scale, strong: false);
        using var small = Theme.Font(15 * scale, strong: false);
        using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        using var file = new StringFormat(StringFormatFlags.NoWrap) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisPath };
        RectangleF Line(int y, int height) => new(S(40), S(y), S(680), S(height));
        g.DrawRectangle(border, S(2), S(2), Width - S(5), Height - S(5));
        int logoWidth = S(148) * logo.Width / logo.Height;
        g.DrawImage(logo, (Width - logoWidth) / 2, S(22), logoWidth, S(148));
        Theme.DrawVersion(g, scale);
        g.DrawString(Texts.LanguageTitle, text, muted, Line(176, 32), center);
        g.DrawString(finished ? Texts.InstalledTitle : Texts.InstallTitle, title, accent, Line(274, 40), center);
        if (finished)
        {
            g.DrawString(Texts.Installed, text, Brushes.White, Line(330, 64), center);
            g.DrawString(Source, text, muted, Line(400, 32), file);
            g.DrawString(Texts.KeepSource, text, Brushes.White, Line(446, 90), center);
        }
        else
        {
            g.DrawString(Texts.InstallHelp, text, Brushes.White, Line(318, 60), center);
            g.DrawString(root, text, muted, Line(384, 32), file);
            g.DrawString(status(), text, failed ? warning : Brushes.White, Line(554, 62), center);
        }
        if (copying != null)
        {
            g.FillRectangle(panel, S(120), S(622), S(520), S(12));
            g.FillRectangle(accent, S(120), S(622), S(520) * (float)Interlocked.Read(ref done) / total, S(12));
        }
        else if (missing.Length > 0) g.DrawString(Texts.Missing(string.Join(", ", missing)), small, warning, Line(618, 84), center);
        for (int i = 0; i < Texts.Legal.Length; i++)
            g.DrawString(Texts.Legal[i], small, muted, new RectangleF(0, S(826 + 22 * i), Width, S(22)), center);
    }

    protected override void Dispose(bool disposing) { if (disposing) { check.Dispose(); refresh.Dispose(); } base.Dispose(disposing); }

    // Retorna true quando o jogo foi copiado. A janela fica aberta até Finish, para o foco passar direto ao menu.
    public static bool Ask(string root)
    {
        var thread = new Thread(() =>
        {
            try
            {
                using var form = new InstallWindow(Screen.PrimaryScreen!.WorkingArea, root);
                form.Shown += (_, _) => { form.Activate(); form.zip.Focus(); };
                current = form;
                Application.Run(form);
                result.TrySetResult(false);
            }
            catch (Exception ex) { result.TrySetException(ex); }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA); // Exigido pelas janelas de escolha de arquivo
        thread.Start();
        return result.Task.GetAwaiter().GetResult();
    }

    public static void Finish()
    {
        try { if (current is { IsDisposed: false, IsHandleCreated: true } form) form.BeginInvoke(form.Close); }
        catch (InvalidOperationException) { } // Já fechou
        current = null;
    }

    // Autoteste: desenha a janela em um arquivo, fora da tela.
    public static void Save(string file, string root, string source, Func<string> status, bool error = false, double progress = -1, string[]? missing = null, bool finished = false)
    {
        using var form = new InstallWindow(new Rectangle(0, 0, 1920, 1080), root) { ShowInTaskbar = false, Location = new Point(-20000, -20000) };
        form.missing = missing ?? [];
        form.Show();
        form.path.Text = source;
        form.check.Stop();
        form.Say(status, error);
        form.install.Enabled = !error;
        if (progress >= 0) { form.copying = new(); form.total = 1000; form.done = (long)(1000 * progress); form.Translate(); }
        if (finished) form.Finished();
        using var image = new Bitmap(form.Width, form.Height);
        form.DrawToBitmap(image, new Rectangle(Point.Empty, form.Size));
        image.Save(file);
        form.copying = null;
    }
}
