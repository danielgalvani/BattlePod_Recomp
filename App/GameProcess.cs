using System.Buffers.Binary;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

// Cria o processo suspenso, deixa o Windows inicializá-lo até o ponto de entrada,
// carrega a DLL na própria thread principal e só então libera o programa.
static unsafe class GameProcess
{
    [StructLayout(LayoutKind.Sequential)]
    struct StartupInfo
    {
        public int Size; public IntPtr Reserved, Desktop, Title;
        public int X, Y, XSize, YSize, XChars, YChars, Fill, Flags;
        public short Show, Reserved2Size; public IntPtr Reserved2, Input, Output, Error;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct ProcessInfo { public IntPtr Process, Thread; public int ProcessId, ThreadId; }

    const string K = "kernel32.dll";
    [DllImport(K, CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool CreateProcessW(string app, StringBuilder command, IntPtr pa, IntPtr ta, bool inherit, uint flags,
        IntPtr environment, string directory, in StartupInfo startup, out ProcessInfo info);
    [DllImport(K, SetLastError = true)] static extern bool ReadProcessMemory(IntPtr p, nint address, byte[] data, nint size, out nint done);
    [DllImport(K, SetLastError = true)] static extern bool WriteProcessMemory(IntPtr p, nint address, byte[] data, nint size, out nint done);
    [DllImport(K, SetLastError = true)] static extern bool FlushInstructionCache(IntPtr p, nint address, nint size);
    [DllImport(K, SetLastError = true)] static extern nint VirtualAllocEx(IntPtr p, nint address, nint size, uint type, uint protect);
    [DllImport(K, SetLastError = true)] static extern bool VirtualProtectEx(IntPtr p, nint address, nint size, uint protect, out uint old);
    [DllImport(K, SetLastError = true)] static extern bool VirtualFreeEx(IntPtr p, nint address, nint size, uint type);
    [DllImport(K, SetLastError = true)] static extern uint ResumeThread(IntPtr thread);
    [DllImport(K, SetLastError = true)] static extern uint SuspendThread(IntPtr thread);
    [DllImport(K, SetLastError = true)] static extern bool GetThreadContext(IntPtr thread, byte* context);
    [DllImport(K, SetLastError = true)] static extern bool SetThreadContext(IntPtr thread, byte* context);
    [DllImport(K)] static extern uint WaitForSingleObject(IntPtr handle, uint ms);
    [DllImport(K)] static extern bool TerminateProcess(IntPtr p, uint code);
    [DllImport(K)] static extern bool CloseHandle(IntPtr handle);
    [DllImport("ntdll.dll")] static extern int NtQueryInformationProcess(IntPtr p, int kind, nint[] info, int size, out int done);

    // CONTEXT x64: ContextFlags em 0x30, Rip em 0xF8, 1232 bytes alinhados em 16.
    const int ContextSize = 1232, FlagsOffset = 0x30, RipOffset = 0xF8;
    const uint ContextFull = 0x10000B;

    public static Process Start(string exe, string arguments, string dll, Action<string> log)
    {
        var startup = new StartupInfo { Size = sizeof(StartupInfo) };
        var command = new StringBuilder($"\"{exe}\" {arguments}");
        // CREATE_SUSPENDED | CREATE_NEW_PROCESS_GROUP
        Check(CreateProcessW(exe, command, 0, 0, false, 0x204, 0, Path.GetDirectoryName(exe)!, startup, out var info), "CreateProcess");
        byte* context = (byte*)NativeMemory.AlignedAlloc(ContextSize, 16);
        bool started = false;
        try
        {
            var managed = Process.GetProcessById(info.ProcessId);
            _ = managed.SafeHandle; // Mantém o código de saída disponível
            nint entry = EntryPoint(info.Process);
            byte[] original = Read(info.Process, entry, 2);
            Write(info.Process, entry, [0xEB, 0xFE]);
            Check(ResumeThread(info.Thread) != uint.MaxValue, "ResumeThread");
            StopAt(info, entry, context, "ponto de entrada");
            Write(info.Process, entry, original);
            log("Ponto de entrada alcançado");

            var saved = new Span<byte>(context, ContextSize).ToArray();
            LoadLibrary(info, dll, context);
            saved.CopyTo(new Span<byte>(context, ContextSize));
            Check(SetThreadContext(info.Thread, context), "SetThreadContext");
            log("DLL carregada: " + dll);
            Check(ResumeThread(info.Thread) != uint.MaxValue, "ResumeThread");
            started = true;
            return managed;
        }
        finally
        {
            if (!started) TerminateProcess(info.Process, 1);
            NativeMemory.AlignedFree(context);
            CloseHandle(info.Thread);
            CloseHandle(info.Process);
        }
    }

    static nint EntryPoint(IntPtr process)
    {
        var basic = new nint[6];
        int status = NtQueryInformationProcess(process, 0, basic, basic.Length * sizeof(nint), out _);
        if (status != 0) throw new IOException($"NtQueryInformationProcess 0x{status:X8}");
        nint image = (nint)BitConverter.ToInt64(Read(process, basic[1] + 0x10, 8)); // PEB.ImageBaseAddress
        int header = BitConverter.ToInt32(Read(process, image + 0x3C, 4));
        byte[] pe = Read(process, image + header, 0x30);
        if (BitConverter.ToUInt32(pe) != 0x4550 || BitConverter.ToUInt16(pe, 4) != 0x8664)
            throw new BadImageFormatException("O executável não é x64.");
        return image + BitConverter.ToInt32(pe, 0x28);
    }

    static void LoadLibrary(in ProcessInfo info, string dll, byte* context)
    {
        // A kernel32 fica no mesmo endereço em todos os processos x64 da sessão.
        nint kernel = NativeLibrary.Load(K);
        nint load = NativeLibrary.GetExport(kernel, "LoadLibraryW");
        nint lastError = NativeLibrary.GetExport(kernel, "GetLastError");
        nint memory = VirtualAllocEx(info.Process, 0, 0x2000, 0x3000, 4);
        Check(memory != 0, "VirtualAllocEx");
        nint data = memory + 0x1000, path = data + 16;
        byte[] text = Encoding.Unicode.GetBytes(dll + "\0");
        if (text.Length > 0x1000 - 16) throw new PathTooLongException(dll);
        var code = new List<byte>();
        void Emit(params byte[] bytes) => code.AddRange(bytes);
        void Address(nint value) { var b = new byte[8]; BinaryPrimitives.WriteInt64LittleEndian(b, value); code.AddRange(b); }
        Emit(0x48, 0x83, 0xEC, 0x28);              // sub rsp, 28h
        Emit(0x48, 0xB9); Address(path);           // mov rcx, path
        Emit(0x48, 0xB8); Address(load);           // mov rax, LoadLibraryW
        Emit(0xFF, 0xD0);                          // call rax
        Emit(0x48, 0xA3); Address(data);           // mov [data], rax
        Emit(0x48, 0xB8); Address(lastError);      // mov rax, GetLastError
        Emit(0xFF, 0xD0);                          // call rax
        Emit(0xA3); Address(data + 8);             // mov [data+8], eax
        Emit(0x48, 0x83, 0xC4, 0x28);              // add rsp, 28h
        nint loop = memory + code.Count;
        Emit(0xEB, 0xFE);                          // jmp $
        Write(info.Process, path, text);
        Write(info.Process, memory, code.ToArray());
        Check(VirtualProtectEx(info.Process, memory, 0x1000, 0x20, out _), "VirtualProtectEx");

        *(long*)(context + RipOffset) = memory;
        Check(SetThreadContext(info.Thread, context), "SetThreadContext");
        Check(ResumeThread(info.Thread) != uint.MaxValue, "ResumeThread");
        StopAt(info, loop, context, "carregamento da DLL");
        byte[] result = Read(info.Process, data, 12);
        if (BitConverter.ToInt64(result) == 0)
            throw new Win32Exception(BitConverter.ToInt32(result, 8), $"LoadLibrary falhou ({BitConverter.ToInt32(result, 8)}): {dll}");
        VirtualFreeEx(info.Process, memory, 0, 0x8000);
    }

    // Retorna com a thread suspensa exatamente no endereço pedido.
    static void StopAt(in ProcessInfo info, nint address, byte* context, string stage)
    {
        var timer = Stopwatch.StartNew();
        while (true)
        {
            if (WaitForSingleObject(info.Process, 20) == 0) throw new IOException($"O processo encerrou durante: {stage}");
            Check(SuspendThread(info.Thread) != uint.MaxValue, "SuspendThread");
            new Span<byte>(context, ContextSize).Clear();
            *(uint*)(context + FlagsOffset) = ContextFull;
            Check(GetThreadContext(info.Thread, context), "GetThreadContext");
            if (*(long*)(context + RipOffset) == address) return;
            Check(ResumeThread(info.Thread) != uint.MaxValue, "ResumeThread");
            if (timer.ElapsedMilliseconds > 30000) throw new TimeoutException($"Tempo esgotado durante: {stage}");
        }
    }

    static byte[] Read(IntPtr process, nint address, int size)
    {
        var data = new byte[size];
        Check(ReadProcessMemory(process, address, data, size, out nint done) && done == size, "ReadProcessMemory");
        return data;
    }
    static void Write(IntPtr process, nint address, byte[] data)
    {
        Check(WriteProcessMemory(process, address, data, data.Length, out nint done) && done == data.Length, "WriteProcessMemory");
        FlushInstructionCache(process, address, data.Length);
    }
    static void Check(bool ok, string operation)
    {
        if (ok) return;
        int error = Marshal.GetLastWin32Error();
        throw new Win32Exception(error, $"{operation} falhou ({error}): {new Win32Exception(error).Message}");
    }
}
