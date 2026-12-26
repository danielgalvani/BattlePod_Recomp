using System.Runtime.InteropServices;
using Microsoft.Win32;

// Preference: 1 = economia de energia, 2 = alto desempenho (valores do Windows e do DXGI).
readonly record struct Gpu(string Name, int Preference);

// Lista as placas e grava a preferência por aplicativo do Windows, a mesma de
// Configurações > Tela > Elementos gráficos. O jogo usa Direct3D 9, em que o Windows escolhe a placa.
static unsafe class Graphics
{
    const string Key = @"Software\Microsoft\DirectX\UserGpuPreferences";

    [StructLayout(LayoutKind.Sequential)]
    struct AdapterDesc // DXGI_ADAPTER_DESC1
    {
        public fixed char Description[128];
        public uint Vendor, Device, SubSystem, Revision;
        public nuint VideoMemory, SystemMemory, SharedMemory;
        public long Luid;
        public uint Flags;
    }

    [DllImport("dxgi.dll")] static extern int CreateDXGIFactory1(in Guid id, out IntPtr factory);

    // Em notebooks com duas placas, cada preferência leva a uma delas. Com uma só, a lista tem um item.
    public static List<Gpu> List()
    {
        var list = new List<Gpu>();
        if (CreateDXGIFactory1(new Guid("c1b6694f-ff09-44a9-b03c-77900a0a1d17"), out IntPtr factory) < 0) return list; // IDXGIFactory6
        try
        {
            if (First(factory, 2) is not { } fast) return list;
            list.Add(new(Name(fast), 2));
            if (First(factory, 1) is { } saving && (saving.Vendor, saving.Device, saving.SubSystem) != (fast.Vendor, fast.Device, fast.SubSystem))
                list.Add(new(Name(saving), 1));
        }
        finally { Marshal.Release(factory); }
        return list;
    }

    static AdapterDesc? First(IntPtr factory, int preference)
    {
        var id = new Guid("29038f61-3839-4626-91fd-086879011a05"); // IDXGIAdapter1
        // Posição 29 da tabela: IDXGIFactory6::EnumAdapterByGpuPreference
        var enumerate = (delegate* unmanaged<IntPtr, uint, int, Guid*, IntPtr*, int>)(*(void***)factory)[29];
        for (uint i = 0; ; i++)
        {
            IntPtr adapter;
            if (enumerate(factory, i, preference, &id, &adapter) < 0) return null;
            try
            {
                AdapterDesc desc;
                // Posição 10: IDXGIAdapter1::GetDesc1. Flags 2 = adaptador por software.
                if (((delegate* unmanaged<IntPtr, AdapterDesc*, int>)(*(void***)adapter)[10])(adapter, &desc) >= 0 && (desc.Flags & 2) == 0)
                    return desc;
            }
            finally { Marshal.Release(adapter); }
        }
    }

    static string Name(AdapterDesc desc) => new string(desc.Description).Replace("(R)", "").Replace("(TM)", "").Trim();

    public static int Load(string exe)
    {
        using var key = Registry.CurrentUser.OpenSubKey(Key);
        return Parse(key?.GetValue(exe) as string);
    }

    public static void Save(string exe, int preference)
    {
        using var key = Registry.CurrentUser.CreateSubKey(Key);
        string? old = key.GetValue(exe) as string, value = Merge(old, preference);
        if (old != value) key.SetValue(exe, value);
    }

    public static int Parse(string? value)
    {
        foreach (string item in (value ?? "").Split(';', StringSplitOptions.TrimEntries))
            if (item is "GpuPreference=1") return 1;
            else if (item is "GpuPreference=2") return 2;
        return 0;
    }

    // Preserva outras opções gráficas que o usuário tenha definido no Windows.
    public static string Merge(string? value, int preference) =>
        string.Concat((value ?? "").Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Where(item => !item.StartsWith("GpuPreference=") && !item.StartsWith("SpecificAdapter="))
            .Select(item => item + ";")) + $"GpuPreference={preference};";
}