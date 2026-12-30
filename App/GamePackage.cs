using System.IO.Compression;
using System.Runtime.InteropServices;

// Arquivos do jogo em um zip ou em uma pasta, prontos para copiar para a pasta do BattlePod.exe.
sealed class GamePackage : IDisposable
{
    sealed record Item(string Path, long Size, Func<Stream> Open, uint? Crc);

    public const string Launcher = "Launcher/RSLauncher.exe";
    const string Game = "Binaries/Win64/SWArcGame-Win64-Shipping.exe";
    // Nossos arquivos: nunca vêm do pacote, mesmo que ele seja uma instalação anterior.
    static readonly string[] own = ["BattlePod.exe", "BattlePod.ini", "BattlePodStandalone", "Licencas", "README.txt"];
    static readonly uint[] crcTable = [.. Enumerable.Range(0, 256).Select(n =>
        Enumerable.Range(0, 8).Aggregate((uint)n, (c, _) => (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1))];

    // Versões reconhecidas, pelo CRC32 do launcher e do jogo.
    public const string Unsupported = "1.10 (JP)"; // Abre, mas para em "USB DONGLE ERROR 2"
    static readonly (string Name, uint Launcher, uint Game)[] versions = [("1.00", 0xE78825AB, 0x295DDA26), (Unsupported, 0xAF25540F, 0x0B4D16DB)];

    readonly ZipArchive? zip;
    readonly List<Item> items;

    public int Count => items.Count;
    public long Size => items.Sum(item => item.Size);
    public string? Version { get; } // null se não for reconhecida

    GamePackage(ZipArchive? zip, List<Item> items)
    {
        this.zip = zip;
        // O launcher por último: sem ele a instalação não conta como feita, e uma interrupção não deixa o jogo pela metade.
        this.items = [.. items.Where(item => Wanted(item.Path)).OrderBy(item => Same(item.Path, Launcher))];
        uint launcher = Crc(Launcher), game = Crc(Game);
        Version = versions.FirstOrDefault(version => version.Launcher == launcher && version.Game == game).Name;
    }

    // Os scripts do fabricante mudam firewall, discos e rede do Windows. O jogo não precisa deles.
    static bool Wanted(string path) => !own.Contains(path.Split('/')[0], StringComparer.OrdinalIgnoreCase) && !path.EndsWith(".ps1", StringComparison.OrdinalIgnoreCase);

    static bool Same(string a, string b) => a.Equals(b, StringComparison.OrdinalIgnoreCase);

    uint Crc(string path)
    {
        var item = items.Find(item => Same(item.Path, path))!;
        if (item.Crc is uint known) return known;
        using var stream = item.Open();
        var buffer = new byte[1 << 20];
        uint crc = ~0u;
        for (int read; (read = stream.Read(buffer)) > 0;) crc = Update(crc, buffer.AsSpan(0, read));
        return ~crc;
    }

    static uint Update(uint crc, ReadOnlySpan<byte> data)
    {
        foreach (byte value in data) crc = crcTable[(byte)(crc ^ value)] ^ (crc >> 8);
        return crc;
    }

    // null se não houver jogo no caminho informado.
    public static GamePackage? Open(string path, string target)
    {
        if (Directory.Exists(path)) return OpenFolder(Path.GetFullPath(path), target);
        if (!File.Exists(path)) return null;
        ZipArchive zip;
        try { zip = ZipFile.OpenRead(path); }
        catch (InvalidDataException) { throw new InvalidDataException(Texts.NotZip); }
        // O jogo pode estar dentro de uma pasta do zip.
        var files = zip.Entries.Where(entry => entry.Name != "").Select(entry => (Entry: entry, Path: entry.FullName.Replace('\\', '/'))).ToList();
        foreach (string prefix in files.Where(file => Same(file.Path, Launcher) || file.Path.EndsWith("/" + Launcher, StringComparison.OrdinalIgnoreCase))
            .Select(file => file.Path[..^Launcher.Length]).OrderBy(prefix => prefix.Length))
            if (files.Exists(file => Same(file.Path, prefix + Game)))
                return new(zip, [.. files.Where(file => file.Path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    .Select(file => new Item(file.Path[prefix.Length..], file.Entry.Length, file.Entry.Open, file.Entry.Crc32))]);
        zip.Dispose();
        return null;
    }

    static GamePackage? OpenFolder(string path, string target)
    {
        // Aceita também a pasta de fora, até dois níveis acima do jogo.
        var near = new EnumerationOptions { RecurseSubdirectories = true, MaxRecursionDepth = 1, IgnoreInaccessible = true };
        string? root = Directory.EnumerateDirectories(path, "*", near).Prepend(path)
            .FirstOrDefault(folder => File.Exists(Path.Combine(folder, Launcher)) && File.Exists(Path.Combine(folder, Game)));
        if (root == null) return null;
        root = Path.TrimEndingDirectorySeparator(root);
        if ((Path.TrimEndingDirectorySeparator(target) + "\\").StartsWith(root + "\\", StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException(Texts.Inside);
        var all = new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0, IgnoreInaccessible = false };
        return new(null, [.. new DirectoryInfo(root).EnumerateFiles("*", all)
            .Select(file => new Item(Path.GetRelativePath(root, file.FullName).Replace('\\', '/'), file.Length, file.OpenRead, null))]);
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool GetDiskFreeSpaceExW(string folder, out long available, IntPtr total, IntPtr free);

    // Mede a pasta, não a letra da unidade: no Wine/Proton, Z: é a raiz do Linux, e a pasta costuma estar em outra partição.
    // null se não der para medir; nesse caso, a cópia segue e o próprio sistema avisa se faltar espaço.
    public static long? FreeSpace(string folder) =>
        GetDiskFreeSpaceExW(Path.TrimEndingDirectorySeparator(folder) + "\\", out long available, IntPtr.Zero, IntPtr.Zero) ? available : null;

    // Se falhar ou for cancelada, apaga só o que ela mesma criou.
    public void CopyTo(string target, Action<long> progress, CancellationToken cancel)
    {
        target = Path.TrimEndingDirectorySeparator(Path.GetFullPath(target));
        if (FreeSpace(target) is long free && free < Size + (100L << 20))
            throw new IOException(Texts.NoSpace(Size, free));
        var files = new List<string>();
        var folders = new List<string>();
        try
        {
            var buffer = new byte[1 << 20];
            long done = 0;
            foreach (var item in items)
            {
                string file = Path.GetFullPath(Path.Combine(target, item.Path));
                if (!file.StartsWith(target + "\\", StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException(Texts.Damaged(item.Path));
                MakeFolder(Path.GetDirectoryName(file)!, folders);
                if (!File.Exists(file)) files.Add(file);
                using var input = item.Open();
                using var output = new FileStream(file, FileMode.Create, FileAccess.Write, FileShare.None, 1);
                uint crc = ~0u;
                long size = 0;
                try
                {
                    for (int read; (read = input.Read(buffer)) > 0;)
                    {
                        cancel.ThrowIfCancellationRequested();
                        output.Write(buffer, 0, read);
                        if (item.Crc != null) crc = Update(crc, buffer.AsSpan(0, read));
                        size += read;
                        progress(done += read);
                    }
                }
                catch (InvalidDataException) { throw new InvalidDataException(Texts.Damaged(item.Path)); }
                if (size != item.Size || (item.Crc is uint expected && expected != ~crc)) throw new InvalidDataException(Texts.Damaged(item.Path));
            }
        }
        catch
        {
            try
            {
                foreach (string file in files) File.Delete(file);
                foreach (string folder in Enumerable.Reverse(folders)) if (!Directory.EnumerateFileSystemEntries(folder).Any()) Directory.Delete(folder);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { } // O motivo original importa mais
            throw;
        }
    }

    static void MakeFolder(string folder, List<string> created)
    {
        if (Directory.Exists(folder)) return;
        MakeFolder(Path.GetDirectoryName(folder)!, created);
        Directory.CreateDirectory(folder);
        created.Add(folder);
    }

    // Componentes da Microsoft que o jogo usa e que não vêm no pacote nem no Windows.
    public static string[] MissingComponents()
    {
        static bool Has(params string[] names) => names.All(name => File.Exists(Path.Combine(Environment.SystemDirectory, name)));
        return [.. new[]
        {
            Has("msvcr100.dll", "msvcp100.dll") ? "" : "Visual C++ 2010 SP1 x64",
            Has("d3dx9_43.dll", "d3dcompiler_43.dll", "d3dx11_43.dll", "x3daudio1_7.dll", "xapofx1_5.dll", "xinput1_3.dll") ? "" : "DirectX End-User Runtimes (June 2010)",
            Has("mfplat.dll", "mf.dll", "mfreadwrite.dll") ? "" : "Windows Media Feature Pack"
        }.Where(name => name != "")];
    }

    public void Dispose() => zip?.Dispose();
}
