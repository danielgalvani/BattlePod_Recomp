// Entrada da BattlePodGame.dll. Derivada de dllmain.cpp, GameDetect.cpp e Global.cpp
// do OpenParrot (GPL-3.0), reduzida ao Star Wars Battle Pod.
#include <StdInc.h>
#include "Utility/InitFunction.h"
#include "Utility/GameDetect.h"
#include "Functions/Global.h"

static void RunMain();
static BYTE originalCode[20];
extern "C" PBYTE originalEP = nullptr;
extern "C" void Main_DoResume();

// Usados por amJvs.cpp, WindowedDx9.cpp e WindowedDxgi.cpp.
GameID GameDetect::currentGame = GameID::Global;
bool GameDetect::enableNesysEmu = false;
bool GameDetect::isNesica = false;
bool GameDetect::isCosplayMahjong = false;
bool GameDetect::isAkaiKatana = false;
bool GameDetect::IsTypeX() { return false; }
bool GameDetect::IsNesicaGame() { return false; }
bool GameDetect::IsCosplayMahjong() { return false; }
void mt6SerialTouchInit() {}

void Trace(const char* text)
{
	wchar_t path[MAX_PATH];
	const DWORD length = GetEnvironmentVariableW(L"BATTLEPOD_SERIAL_LOG", path, MAX_PATH);
	if (!length || length >= MAX_PATH) return;
	FILE* file = nullptr;
	if (_wfopen_s(&file, path, L"a")) return;
	SYSTEMTIME now;
	GetLocalTime(&now);
	fprintf(file, "%02d:%02d:%02d.%03d pid=%lu BattlePodGame %s\n", now.wHour, now.wMinute, now.wSecond, now.wMilliseconds, GetCurrentProcessId(), text);
	fclose(file);
}

static uint32_t ImageCrc()
{
	// Mesmo cálculo do OpenParrot: cabeçalho em memória sem o endereço de carga.
	char header[0x400];
	memcpy(header, GetModuleHandle(nullptr), sizeof(header));
	const DWORD pe = *reinterpret_cast<DWORD*>(header + 0x3C);
	if (pe > sizeof(header) - 64) return 0;
	for (DWORD offset : { 0x18, 0x1C, 50, 54 })
		*reinterpret_cast<DWORD*>(header + pe + offset) = 0;
	return GetCRC32(header, sizeof(header));
}

void GameDetect::DetectCurrentGame()
{
	const uint32_t crc = ImageCrc();
	switch (crc)
	{
	case 0xf3d3f699: currentGame = GameID::StarWarsEs3XLauncher; Trace("RSLauncher"); break;
	case 0x5424a6d8: currentGame = GameID::StarWarsJapEs3XLauncher; Trace("RSLauncher JP"); break;
	case 0x8505c794: currentGame = GameID::StarWarsEs3X; Trace("SWArcGame"); break;
	case 0xe1e9e32c: currentGame = GameID::StarWarsJapEs3X; Trace("SWArcGame JP"); break;
	default:
		char text[64];
		sprintf_s(text, "executavel desconhecido crc=%08X", crc);
		Trace(text);
		break;
	}
}

// O jogo e o RSLauncher também fecham com Esc. O BattlePod.exe informa a tecla de saída
// e ela é retirada das mensagens, para que só a pergunta de saída a use.
static WPARAM exitKey;
static BOOL(WINAPI* originalPeek)(LPMSG, HWND, UINT, UINT, UINT);
static BOOL(WINAPI* originalGet)(LPMSG, HWND, UINT, UINT);

static void HideExitKey(LPMSG message)
{
	if (message && message->message >= WM_KEYFIRST && message->message <= WM_KEYLAST && message->wParam == exitKey)
		message->message = WM_NULL;
}

static BOOL WINAPI PeekHook(LPMSG message, HWND window, UINT first, UINT last, UINT flags)
{
	const BOOL result = originalPeek(message, window, first, last, flags);
	if (result) HideExitKey(message);
	return result;
}

static BOOL WINAPI GetHook(LPMSG message, HWND window, UINT first, UINT last)
{
	const BOOL result = originalGet(message, window, first, last);
	if (result > 0) HideExitKey(message);
	return result;
}

static void FilterExitKey()
{
	char value[8];
	const DWORD length = GetEnvironmentVariableA("BATTLEPOD_EXIT_KEY", value, sizeof(value));
	if (!length || length >= sizeof(value)) return;
	exitKey = static_cast<WPARAM>(atoi(value));
	if (!exitKey || exitKey > 255) return;
	MH_Initialize();
	const bool ready = MH_CreateHookApi(L"user32.dll", "PeekMessageW", PeekHook, (void**)&originalPeek) == MH_OK
		&& MH_CreateHookApi(L"user32.dll", "GetMessageW", GetHook, (void**)&originalGet) == MH_OK
		&& MH_EnableHook(MH_ALL_HOOKS) == MH_OK;
	Trace(ready ? "tecla de saida filtrada" : "FALHA ao filtrar a tecla de saida");
}

// Troca só o título visível do launcher; o arquivo e a classe da janela continuam RSLauncher.
static HWND(WINAPI* originalCreateWindow)(DWORD, LPCWSTR, LPCWSTR, DWORD, int, int, int, int, HWND, HMENU, HINSTANCE, LPVOID);

static HWND WINAPI CreateWindowHook(DWORD exStyle, LPCWSTR className, LPCWSTR title, DWORD style, int x, int y,
	int width, int height, HWND parent, HMENU menu, HINSTANCE instance, LPVOID param)
{
	if (title && wcscmp(title, L"RSLauncher") == 0) title = L"BattlePodLauncher";
	return originalCreateWindow(exStyle, className, title, style, x, y, width, height, parent, menu, instance, param);
}

static void RenameLauncher()
{
	if (GameDetect::currentGame != GameID::StarWarsEs3XLauncher && GameDetect::currentGame != GameID::StarWarsJapEs3XLauncher) return;
	MH_Initialize();
	const bool ready = MH_CreateHookApi(L"user32.dll", "CreateWindowExW", CreateWindowHook, (void**)&originalCreateWindow) == MH_OK
		&& MH_EnableHook(MH_ALL_HOOKS) == MH_OK;
	if (!ready) Trace("FALHA ao trocar o titulo do launcher");
}

// O launcher de fliperama pode reiniciar o Windows e, na versão japonesa, mudar o IP por PowerShell
// (recusado em CreateProcessWHook). Num computador comum, nada disso pode acontecer.
static BOOL WINAPI ExitWindowsHook(UINT flags, DWORD)
{
	char text[64];
	sprintf_s(text, "reinicio do Windows recusado (%X)", flags);
	Trace(text);
	return TRUE;
}

static void ProtectWindows()
{
	MH_Initialize();
	if (MH_CreateHookApi(L"user32.dll", "ExitWindowsEx", ExitWindowsHook, NULL) != MH_OK || MH_EnableHook(MH_ALL_HOOKS) != MH_OK)
		Trace("FALHA ao proteger o Windows");
}

static void Main_DoInit()
{
	RunMain();
	DWORD oldProtect;
	VirtualProtect(originalEP, sizeof(originalCode), PAGE_EXECUTE_READWRITE, &oldProtect);
	memcpy(originalEP, originalCode, sizeof(originalCode));
	VirtualProtect(originalEP, sizeof(originalCode), oldProtect, &oldProtect);
	FlushInstructionCache(GetCurrentProcess(), originalEP, sizeof(originalCode));
	Main_DoResume();
}

// Adia a inicialização para o ponto de entrada, fora do loader lock.
static void Main_SetSafeInit()
{
	auto module = reinterpret_cast<BYTE*>(GetModuleHandle(nullptr));
	auto dos = reinterpret_cast<PIMAGE_DOS_HEADER>(module);
	auto nt = reinterpret_cast<PIMAGE_NT_HEADERS>(module + dos->e_lfanew);
	PBYTE ep = module + nt->OptionalHeader.AddressOfEntryPoint;
	memcpy(originalCode, ep, sizeof(originalCode));
	DWORD oldProtect;
	if (!VirtualProtect(ep, sizeof(originalCode), PAGE_EXECUTE_READWRITE, &oldProtect)) return;
	ep[0] = 0x48; // mov rax, Main_DoInit
	ep[1] = 0xB8;
	*reinterpret_cast<uint64_t*>(ep + 2) = reinterpret_cast<uint64_t>(Main_DoInit);
	ep[10] = 0xFF; // jmp rax
	ep[11] = 0xE0;
	VirtualProtect(ep, sizeof(originalCode), oldProtect, &oldProtect);
	FlushInstructionCache(GetCurrentProcess(), ep, sizeof(originalCode));
	originalEP = ep;
}

static void RunMain()
{
	static bool initialized;
	if (initialized) return;
	initialized = true;
	GameDetect::DetectCurrentGame();
	if (GameDetect::currentGame == GameID::Global) return; // Não altera outros programas
	ProtectWindows();
	InitFunction::RunFunctions(GameID::Global);
	InitFunction::RunFunctions(GameDetect::currentGame);
	FilterExitKey();
	RenameLauncher();
	Trace("pronto");
}

BOOL APIENTRY DllMain(HMODULE, DWORD reason, LPVOID)
{
	if (reason == DLL_PROCESS_ATTACH) Main_SetSafeInit();
	return TRUE;
}

extern "C" __declspec(dllexport) void InitializeASI()
{
	RunMain();
}
