#include <StdInc.h>
#ifdef _M_AMD64
#include "Utility/ES3XLauncherHook.h"
#include "Utility/InitFunction.h"
#include "Functions/Global.h"
#include "Utility/GameDetect.h"


DWORD WINAPI XInputStateStarWars
(
	__in  DWORD  dwUserIndex,	// Index of the gamer associated with the device
	__out DWORD* pState			// Receives the current state
)
{
	if ((GameDetect::currentGame == GameID::StarWarsEs3X) || (GameDetect::currentGame == GameID::StarWarsJapEs3X))
	{
		return ERROR_SUCCESS;
	}
	else
	{
		return ERROR_DEVICE_NOT_CONNECTED;
	}
}

static unsigned char hasp_buffer[0xD40];

static void GenerateDongleData()
{
	memset(hasp_buffer, 0, 0xD40);
	hasp_buffer[0] = 0x01;
	hasp_buffer[0x13] = 0x01;
	hasp_buffer[0x17] = 0x0A;
	hasp_buffer[0x1B] = 0x04;
	hasp_buffer[0x1C] = 0x3B;
	hasp_buffer[0x1D] = 0x6B;
	hasp_buffer[0x1E] = 0x40;
	hasp_buffer[0x1F] = 0x87;

	hasp_buffer[0x23] = 0x01;
	hasp_buffer[0x27] = 0x0A;
	hasp_buffer[0x2B] = 0x04;
	hasp_buffer[0x2C] = 0x3B;
	hasp_buffer[0x2D] = 0x6B;
	hasp_buffer[0x2E] = 0x40;
	hasp_buffer[0x2F] = 0x87;
	memcpy(hasp_buffer + 0xD00, "274320990002", 12);
	hasp_buffer[0xD3E] = 0x6A;
	hasp_buffer[0xD3F] = 0x95;
}


#define HASP_STATUS_OK 0
static unsigned int Hook_hasp_login(int feature_id, void* vendor_code, int hasp_handle) {
#ifdef _DEBUG
	OutputDebugStringA("hasp_login\n");
#endif
	return HASP_STATUS_OK;
}

static unsigned int Hook_hasp_logout(int hasp_handle) {
#ifdef _DEBUG
	OutputDebugStringA("hasp_logout\n");
#endif
	return HASP_STATUS_OK;
}

static unsigned int Hook_hasp_encrypt(int hasp_handle, unsigned char* buffer, unsigned int buffer_size) {
#ifdef _DEBUG
	OutputDebugStringA("hasp_encrypt\n");
#endif
	return HASP_STATUS_OK;
}

static unsigned int Hook_hasp_decrypt(int hasp_handle, unsigned char* buffer, unsigned int buffer_size) {
#ifdef _DEBUG
	OutputDebugStringA("hasp_decrypt\n");
#endif
	return HASP_STATUS_OK;
}

static unsigned int Hook_hasp_get_size(int hasp_handle, int hasp_fileid, unsigned int* hasp_size) {
#ifdef _DEBUG
	OutputDebugStringA("hasp_get_size\n");
#endif
	*hasp_size = 0xD40; // Max addressable size by the game... absmax is 4k
	return HASP_STATUS_OK;
}

static unsigned int Hook_hasp_read(int hasp_handle, int hasp_fileid, unsigned int offset, unsigned int length, unsigned char* buffer) {
#ifdef _DEBUG
	OutputDebugStringA("hasp_read\n");
#endif
	memcpy(buffer, hasp_buffer + offset, length);
	return HASP_STATUS_OK;
}

static unsigned int Hook_hasp_write(int hasp_handle, int hasp_fileid, unsigned int offset, unsigned int length, unsigned char* buffer) {
	return HASP_STATUS_OK;
}

BOOL (*WINAPI g_origSetWindowPos)(
	HWND hWnd,
	HWND hWndInsertAfter,
	int  X,
	int  Y,
	int  cx,
	int  cy,
	UINT uFlags
);

BOOL SetWindowPosHook(
	HWND hWnd,
	HWND hWndInsertAfter,
	int  X,
	int  Y,
	int  cx,
	int  cy,
	UINT uFlags
)
{
	if((DWORD_PTR)hWndInsertAfter && (DWORD_PTR)HWND_TOPMOST)
	{
		return g_origSetWindowPos(hWnd, HWND_TOP, X, Y, cx, cy, uFlags);
	}
	return g_origSetWindowPos(hWnd, hWndInsertAfter, X, Y, cx, cy, uFlags);
}

char newFileName[MAX_PATH];

static bool IsSaveDrive(LPCSTR filename)
{
	if ((filename[0] == 'f' || filename[0] == 'F' || filename[0] == 'g' || filename[0] == 'G') && filename[1] == ':')
	{
		return true;
	}
	return false;
}

UINT (WINAPI *g_origGetDriveTypeA)(
	LPCSTR lpRootPathName
);

UINT GetDriveTypeAHook(
	LPCSTR lpRootPathName
)
{
	if (IsSaveDrive(lpRootPathName))
	{
		return 3;
	}
	return g_origGetDriveTypeA(lpRootPathName);
}

errno_t (WINAPI *g_orig_sopen_s)(
	int* pfh,
	const char* filename,
	int oflag,
	int shflag,
	int pmode
);

errno_t _sopen_sHook(
	int* pfh,
	const char* filename,
	int oflag,
	int shflag,
	int pmode
)
{
	if (IsSaveDrive(filename))
	{
		memset(newFileName, 0, MAX_PATH);
		if(GetCurrentDirectoryA(MAX_PATH, newFileName) == 0)
		{
			// for some reason current dir fails, so we will just save as usual
			g_orig_sopen_s(pfh, filename, oflag, shflag, pmode);
		}
		
		memcpy(newFileName + strlen(newFileName), "\\OpenParrot\\", 12);
		newFileName[strlen(newFileName)] = tolower(filename[0]);
		newFileName[strlen(newFileName)] = '\\';
		memcpy(newFileName + strlen(newFileName), filename + 3, strlen(filename) - 3);
		
		return g_orig_sopen_s(pfh, newFileName, oflag, shflag, pmode);
	}
	return g_orig_sopen_s(pfh, filename, oflag, shflag, pmode);
}

int (WINAPI *g_orig_mkdir)(
	const char* dirname
);

int _mkdirHook(
	const char* dirname
)
{
	if (IsSaveDrive(dirname))
	{
		memset(newFileName, 0, MAX_PATH);
		if (GetCurrentDirectoryA(MAX_PATH, newFileName) == 0)
		{
			return g_orig_mkdir(dirname);
		}
		memcpy(newFileName + strlen(newFileName), "\\OpenParrot\\", 12);
		newFileName[strlen(newFileName)] = tolower(dirname[0]);
		newFileName[strlen(newFileName)] = '\\';
		memcpy(newFileName + strlen(newFileName), dirname + 3, strlen(dirname) - 3);
		return g_orig_mkdir(newFileName);
	}
	return g_orig_mkdir(dirname);
}


// BattlePod: tamanho da janela e do desenho escolhidos no menu (BATTLEPOD_WINDOW e BATTLEPOD_RENDER, "2560x1440").
// Uma função do jogo, chamada por script, guarda o tamanho do desenho em duas variáveis
// e pede uma janela fixa de 1920x1080. Só essa chamada é alterada.
void Trace(const char* text);
static void(__fastcall* ResizeOriginal)(char* self, unsigned width, unsigned height, unsigned fullscreen, int x, int y);

static bool ReadSize(const char* name, unsigned& width, unsigned& height)
{
	char value[16];
	const DWORD length = GetEnvironmentVariableA(name, value, sizeof(value));
	return length && length < sizeof(value) && sscanf_s(value, "%ux%u", &width, &height) == 2 &&
		width >= 640 && height >= 360 && width <= 8192 && height <= 8192;
}

static void __fastcall ResizeHook(char* self, unsigned width, unsigned height, unsigned fullscreen, int x, int y)
{
	const uintptr_t imageBase = (uintptr_t)GetModuleHandleA(0);
	if ((uintptr_t)_ReturnAddress() == imageBase + 0x9F904D)
	{
		unsigned* render = reinterpret_cast<unsigned*>(imageBase + 0x14FF6B0);
		char text[120];
		sprintf_s(text, "resolucao original: janela %ux%u desenho %ux%u", width, height, render[0], render[1]);
		Trace(text);
		ReadSize("BATTLEPOD_WINDOW", width, height);
		ReadSize("BATTLEPOD_RENDER", render[0], render[1]);
	}
	ResizeOriginal(self, width, height, fullscreen, x, y);
}

// BattlePod: ultrawide. O jogo desenha duas câmeras, giradas 45 graus para cada lado, uma em cada metade da imagem.
// No fim, um mapa junta as duas numa imagem plana (ver ExtendWarpMap em WindowedDx9.cpp).
// Cada câmera tem 90 graus na horizontal, e a altura vem da proporção da imagem: em ultrawide faltaria em cima e embaixo.
// Aqui a altura volta a ser a de 16:9. Em 16:9 este gancho não é instalado.
static float ultrawideAspect;
static float* (__fastcall* PerspectiveOriginal)(float* self, float halfX, float halfY, float scaleX, float scaleY, float nearZ, float farZ);

static float* __fastcall PerspectiveHook(float* self, float halfX, float halfY, float scaleX, float scaleY, float nearZ, float farZ)
{
	// Só a câmera do jogador (+52FE90), em que scaleY é a proporção de meia imagem.
	if ((uintptr_t)_ReturnAddress() == (uintptr_t)GetModuleHandleA(0) + 0x5305BE &&
		scaleX == 1.0f && fabsf(scaleY - ultrawideAspect / 2) < 0.02f)
		scaleY = 8.0f / 9.0f;
	return PerspectiveOriginal(self, halfX, halfY, scaleX, scaleY, nearZ, farZ);
}
static void EnableUltrawide(uintptr_t imageBase)
{
	unsigned width, height;
	if (!ReadSize("BATTLEPOD_RENDER", width, height) || width * 9 <= height * 16 + 16) return;
	ultrawideAspect = (float)width / height;
	void* perspective = (void*)(imageBase + 0x516110);
	const bool ready = !memcmp(perspective, "\x40\x53\x48\x83\xEC\x70\xF3\x0F\x10\xAC\x24\xA8", 12) &&
		MH_CreateHook(perspective, PerspectiveHook, (void**)&PerspectiveOriginal) == MH_OK && MH_EnableHook(perspective) == MH_OK;
	Trace(ready ? "ultrawide ligado" : "FALHA ao preparar o ultrawide");
}
// BattlePod: a câmera do computador fica bloqueada, salvo com BATTLEPOD_CAMERA=1 (Camera=on no BattlePod.ini).
// A rotina +9FC380 passa a sair sempre pelo caminho de falha do próprio jogo, antes de procurar câmeras.
// O restante continua no lugar; sem câmera, os scripts do jogo a tratam como indisponível.
static void BlockCamera(uintptr_t imageBase)
{
	char value[4];
	if (GetEnvironmentVariableA("BATTLEPOD_CAMERA", value, sizeof(value)) == 1 && value[0] == '1')
	{
		Trace("camera liberada");
		return;
	}
	const uintptr_t timerA = imageBase + 0x9FC399, timerB = imageBase + 0x9FC3A2, failed = imageBase + 0x9FC3DD;
	if (memcmp((void*)timerA, "\x75\x13", 2) || memcmp((void*)timerB, "\x75\x0A", 2) ||
		memcmp((void*)failed, "\x0F\x88\x45\x01\x00\x00", 6))
	{
		Trace("FALHA ao bloquear a camera");
		return;
	}
	injector::MakeNOP(timerA, 2, true); // Sem o aviso de erro de câmera, que duraria 3 s
	injector::MakeNOP(timerB, 2, true);
	injector::WriteMemory<WORD>(failed, 0xE990, true); // js vira jmp, com o mesmo destino
	Trace("camera bloqueada");
}

// BattlePod: pausa. O BattlePod.exe liga e desliga o evento BattlePod-Pause.
// +43B110 é a função do motor que responde se o jogo está pausado; +A21110, do som (Wwise), quantos trechos preparar agora.
// Bloquear a mistura inteira não serve: a fila de comandos do som enche em segundos e o jogo trava à espera dela.
static HANDLE pauseEvent;
static int(__fastcall* IsPausedOriginal)(void* world);
static int(__fastcall* SoundNeededOriginal)();

static bool PauseRequested()
{
	return WaitForSingleObject(pauseEvent, 0) == WAIT_OBJECT_0;
}

static int __fastcall IsPausedHook(void* world)
{
	static bool last; // Só a linha principal do jogo chama esta função
	const bool now = PauseRequested();
	if (now != last)
	{
		last = now;
		Trace(now ? "pausa ligada" : "pausa desligada");
	}
	return now ? 1 : IsPausedOriginal(world);
}

static int __fastcall SoundNeededHook()
{
	return PauseRequested() ? 0 : SoundNeededOriginal(); // Sem novos trechos, o som para e depois segue do mesmo ponto
}

static void EnablePause(uintptr_t imageBase)
{
	void* isPaused = (void*)(imageBase + 0x43B110);
	void* soundNeeded = (void*)(imageBase + 0xA21110);
	pauseEvent = CreateEventA(nullptr, TRUE, FALSE, "BattlePod-Pause");
	const bool ready = pauseEvent && !memcmp(isPaused, "\x40\x53\x48\x83\xEC\x20\x33\xD2", 8) &&
		!memcmp(soundNeeded, "\x48\x89\x5C\x24\x10\x57\x48\x83\xEC\x20", 10) &&
		MH_CreateHook(isPaused, IsPausedHook, (void**)&IsPausedOriginal) == MH_OK &&
		MH_CreateHook(soundNeeded, SoundNeededHook, (void**)&SoundNeededOriginal) == MH_OK &&
		MH_EnableHook(isPaused) == MH_OK && MH_EnableHook(soundNeeded) == MH_OK;
	Trace(ready ? "pausa disponivel" : "FALHA ao preparar a pausa");
}

// BattlePod: opções do menu de operador escolhidas no menu inicial. No launcher, +45CD0 recebe o nome de uma opção
// (std::string) e devolve o número salvo. Sem a variável de ambiente, vale o que está salvo. Nada é gravado.
static const int Paid = -2;
static struct { const char* name; const char* variable; int maximum; int value; bool traced; } operatorOptions[] =
{
	{ "varGameDifficulty", "BATTLEPOD_DIFFICULTY", 4 },
	{ "varSndVolumeGame", "BATTLEPOD_VOLUME", 15 },
	{ "varSndVolumeAttract", "BATTLEPOD_DEMO_VOLUME", 15 },
	{ "varSettingLanguage", "BATTLEPOD_LANGUAGE", 8 },
	// Custo zero é o Free Play do jogo; Paid usa o custo salvo.
	{ "varGameCost" },
	{ "varContinueCost" },
};
static int(__fastcall* ReadOptionOriginal)(char* name, int fallback);

static int __fastcall ReadOptionHook(char* name, int fallback)
{
	// A função original libera o texto: comparar antes. Textos de 16 letras ou mais ficam fora do objeto.
	const char* text = *reinterpret_cast<size_t*>(name + 0x18) >= 16 ? *reinterpret_cast<char**>(name) : name;
	int found = -1;
	for (int i = 0; i < _countof(operatorOptions); i++)
		if (operatorOptions[i].value != -1 && !strcmp(text, operatorOptions[i].name)) found = i;
	const int saved = ReadOptionOriginal(name, fallback);
	if (found < 0) return saved;
	auto& option = operatorOptions[found];
	const int used = option.value != Paid ? option.value : saved > 0 ? saved : 1;
	if (!option.traced)
	{
		option.traced = true;
		char line[100];
		sprintf_s(line, "opcao %s: salva %d, usada %d", option.name, saved, used);
		Trace(line);
	}
	return used;
}

static void ApplyOperatorOptions(uintptr_t imageBase)
{
	char value[4];
	const bool paid = GetEnvironmentVariableA("BATTLEPOD_FREE_PLAY", value, sizeof(value)) == 1 && value[0] == '0';
	for (auto& option : operatorOptions)
	{
		if (!option.variable) { option.value = paid ? Paid : 0; continue; }
		const DWORD length = GetEnvironmentVariableA(option.variable, value, sizeof(value));
		option.value = length && length < sizeof(value) ? atoi(value) : -1;
		if (option.value > option.maximum) option.value = -1;
	}
	void* target = (void*)(imageBase + 0x45CD0);
	if (memcmp(target, "\x40\x57\x48\x81\xEC\x90\x00\x00\x00\x48\xC7\x44\x24\x68", 14) ||
		MH_CreateHook(target, ReadOptionHook, (void**)&ReadOptionOriginal) != MH_OK || MH_EnableHook(target) != MH_OK)
		Trace("FALHA ao aplicar as opcoes do jogo");
	// O menu de operador salvo tem Free Play ligado, o que pode pular a leitura do custo: sempre ler.
	if (!memcmp((void*)(imageBase + 0x4DBAD), "\x85\xC0\x74\x45", 4)) injector::WriteMemory<BYTE>(imageBase + 0x4DBAF, 0xEB, true);
	else Trace("FALHA ao preparar o Free Play");
}

extern LPCSTR hookPort;

static InitFunction StarWarsJapEs3XFunc([]()
	{
		uintptr_t imageBase = (uintptr_t)GetModuleHandleA(0);

		hookPort = "COM3";

		GenerateDongleData();

		MH_Initialize();
		MH_CreateHookApi(L"hasp_windows_x64_100610.dll", "hasp_write", Hook_hasp_write, NULL);
		MH_CreateHookApi(L"hasp_windows_x64_100610.dll", "hasp_read", Hook_hasp_read, NULL);
		MH_CreateHookApi(L"hasp_windows_x64_100610.dll", "hasp_get_size", Hook_hasp_get_size, NULL);
		MH_CreateHookApi(L"hasp_windows_x64_100610.dll", "hasp_decrypt", Hook_hasp_decrypt, NULL);
		MH_CreateHookApi(L"hasp_windows_x64_100610.dll", "hasp_encrypt", Hook_hasp_encrypt, NULL);
		MH_CreateHookApi(L"hasp_windows_x64_100610.dll", "hasp_logout", Hook_hasp_logout, NULL);
		MH_CreateHookApi(L"hasp_windows_x64_100610.dll", "hasp_login", Hook_hasp_login, NULL);
		MH_CreateHookApi(L"xinput1_3.dll", "XInputGetState", &XInputStateStarWars, NULL);
		MH_EnableHook(MH_ALL_HOOKS);

		// Remove o aviso de erro da câmera
		injector::MakeNOP(imageBase + 0xD2BAE, 6, true);

	}, GameID::StarWarsJapEs3X);

static InitFunction StarWarsEs3XFunc([]()
{
	FILE* gameHookMarker = fopen("OpenParrot\\starwars_game_marker.txt", "ab");
	if (gameHookMarker)
	{
		fputs("StarWarsEs3X\n", gameHookMarker);
		fclose(gameHookMarker);
	}
	uintptr_t imageBase = (uintptr_t)GetModuleHandleA(0);

	hookPort = "COM3";
	
	GenerateDongleData();

	MH_Initialize();
	MH_CreateHookApi(L"hasp_windows_x64_100610.dll", "hasp_write", Hook_hasp_write, NULL);
	MH_CreateHookApi(L"hasp_windows_x64_100610.dll", "hasp_read", Hook_hasp_read, NULL);
	MH_CreateHookApi(L"hasp_windows_x64_100610.dll", "hasp_get_size", Hook_hasp_get_size, NULL);
	MH_CreateHookApi(L"hasp_windows_x64_100610.dll", "hasp_decrypt", Hook_hasp_decrypt, NULL);
	MH_CreateHookApi(L"hasp_windows_x64_100610.dll", "hasp_encrypt", Hook_hasp_encrypt, NULL);
	MH_CreateHookApi(L"hasp_windows_x64_100610.dll", "hasp_logout", Hook_hasp_logout, NULL);
	MH_CreateHookApi(L"hasp_windows_x64_100610.dll", "hasp_login", Hook_hasp_login, NULL);
	MH_CreateHookApi(L"xinput1_3.dll", "XInputGetState", &XInputStateStarWars, NULL);
	if (MH_CreateHook((void*)(imageBase + 0x9DEC50), ResizeHook, (void**)&ResizeOriginal) != MH_OK)
		Trace("FALHA ao interceptar a resolucao");
	MH_EnableHook(MH_ALL_HOOKS);

	// Remove o aviso de erro da câmera
	injector::MakeNOP(imageBase + 0xD82EE, 6, true);
	BlockCamera(imageBase);
	EnablePause(imageBase);
	EnableUltrawide(imageBase);

}, GameID::StarWarsEs3X);

static InitFunction StarWarsEs3XLauncherFunc([]()
{
		FILE* hookMarker = fopen("OpenParrot\\starwars_hook_marker.txt", "ab");
		if (hookMarker)
		{
			fputs("StarWarsEs3XLauncher\n", hookMarker);
			fclose(hookMarker);
		}
	uintptr_t imageBase = (uintptr_t)GetModuleHandleA(0);

	// RSLauncher owns the JVS relay for the child game and must remain alive.
	// Its receive loop waits for four stable COMSTAT samples but polls each one
	// every 2 ms. That loop consumes roughly half a CPU core under Box64. Android
	// can request a 4 ms poll here, which keeps the relay aligned with a 60 Hz
	// game while leaving native Windows and Linux/Wine launches unchanged.
	char jvsPollIntervalValue[8] = {};
	const DWORD jvsPollIntervalLength = GetEnvironmentVariableA(
		"TP_STARWARS_JVS_POLL_MS",
		jvsPollIntervalValue,
		sizeof(jvsPollIntervalValue));
	if (jvsPollIntervalLength > 0 &&
		jvsPollIntervalLength < sizeof(jvsPollIntervalValue))
	{
		const unsigned long jvsPollInterval = strtoul(
			jvsPollIntervalValue, nullptr, 10);
		const uintptr_t jvsPollInstruction = imageBase + 0x348C1;
		if (jvsPollInterval >= 2 && jvsPollInterval <= 8 &&
			*reinterpret_cast<BYTE*>(jvsPollInstruction) == 0xB9 &&
			*reinterpret_cast<DWORD*>(jvsPollInstruction + 1) == 2)
		{
			injector::WriteMemory<DWORD>(
				jvsPollInstruction + 1,
				static_cast<DWORD>(jvsPollInterval),
				true);
		}
	}

	GenerateDongleData();

	MH_Initialize();
	MH_CreateHookApi(L"kernel32.dll", "CreateProcessW", CreateProcessWHook, (void**)&g_origCreateProcessW);
	MH_CreateHookApi(L"kernel32.dll", "GetDriveTypeA", GetDriveTypeAHook, (void**)&g_origGetDriveTypeA);
	MH_CreateHookApi(L"hasp_windows_x64_100610.dll", "hasp_write", Hook_hasp_write, NULL);
	MH_CreateHookApi(L"hasp_windows_x64_100610.dll", "hasp_read", Hook_hasp_read, NULL);
	MH_CreateHookApi(L"hasp_windows_x64_100610.dll", "hasp_get_size", Hook_hasp_get_size, NULL);
	MH_CreateHookApi(L"hasp_windows_x64_100610.dll", "hasp_decrypt", Hook_hasp_decrypt, NULL);
	MH_CreateHookApi(L"hasp_windows_x64_100610.dll", "hasp_encrypt", Hook_hasp_encrypt, NULL);
	MH_CreateHookApi(L"hasp_windows_x64_100610.dll", "hasp_logout", Hook_hasp_logout, NULL);
	MH_CreateHookApi(L"hasp_windows_x64_100610.dll", "hasp_login", Hook_hasp_login, NULL);
	MH_CreateHookApi(L"user32.dll", "SetWindowPos", SetWindowPosHook, (void**)&g_origSetWindowPos);
	MH_CreateHookApi(L"msvcr100.dll", "_sopen_s", _sopen_sHook, (void**)&g_orig_sopen_s);
	MH_CreateHookApi(L"msvcr100.dll", "_mkdir", _mkdirHook, (void**)&g_orig_mkdir);
	MH_EnableHook(MH_ALL_HOOKS);

	ApplyOperatorOptions(imageBase);

	// Ignore Projector Error
	injector::WriteMemory<BYTE>(imageBase + 0x35580, 0xC3, true);

	// Don't minimize all windows
	injector::MakeNOP(imageBase + 0x33AE2, 6);
	injector::WriteMemory<WORD>(imageBase + 0x33A45, 0xE990, true);

	// Don't hide cursor pls
	injector::MakeNOP(imageBase + 0x342B3, 6);

	memset(newFileName, 0, MAX_PATH);
	GetCurrentDirectoryA(MAX_PATH, newFileName);
	memcpy(newFileName + strlen(newFileName), "\\OpenParrot\\", 12);
	CreateDirectoryA(newFileName, nullptr);
	newFileName[strlen(newFileName)] = 'f';
	CreateDirectoryA(newFileName, nullptr);
	newFileName[strlen(newFileName) - 1] = 'g';
	CreateDirectoryA(newFileName, nullptr);
	
	hookPort = "COM3";
}, GameID::StarWarsEs3XLauncher);

static InitFunction StarWarsJapEs3XLauncherFunc([]()
{
	uintptr_t imageBase = (uintptr_t)GetModuleHandleA(0);

	GenerateDongleData();

	MH_Initialize();
	MH_CreateHookApi(L"kernel32.dll", "CreateProcessW", CreateProcessWHook, (void**)& g_origCreateProcessW);
	MH_CreateHookApi(L"kernel32.dll", "GetDriveTypeA", GetDriveTypeAHook, (void**)&g_origGetDriveTypeA);
	MH_CreateHookApi(L"hasp_windows_x64_100610.dll", "hasp_write", Hook_hasp_write, NULL);
	MH_CreateHookApi(L"hasp_windows_x64_100610.dll", "hasp_read", Hook_hasp_read, NULL);
	MH_CreateHookApi(L"hasp_windows_x64_100610.dll", "hasp_get_size", Hook_hasp_get_size, NULL);
	MH_CreateHookApi(L"hasp_windows_x64_100610.dll", "hasp_decrypt", Hook_hasp_decrypt, NULL);
	MH_CreateHookApi(L"hasp_windows_x64_100610.dll", "hasp_encrypt", Hook_hasp_encrypt, NULL);
	MH_CreateHookApi(L"hasp_windows_x64_100610.dll", "hasp_logout", Hook_hasp_logout, NULL);
	MH_CreateHookApi(L"hasp_windows_x64_100610.dll", "hasp_login", Hook_hasp_login, NULL);
	MH_CreateHookApi(L"user32.dll", "SetWindowPos", SetWindowPosHook, (void**)&g_origSetWindowPos);
	MH_CreateHookApi(L"msvcr100.dll", "_sopen_s", _sopen_sHook, (void**)&g_orig_sopen_s);
	MH_CreateHookApi(L"msvcr100.dll", "_mkdir", _mkdirHook, (void**)&g_orig_mkdir);
	MH_EnableHook(MH_ALL_HOOKS);

	// Ignore Projector Error
	injector::WriteMemory<BYTE>(imageBase + 0x3E4D0, 0xC3, true);

	// Ignore powershell
	injector::MakeRET(imageBase + 0x5E440);
	injector::MakeRET(imageBase + 0x5E540);

	memset(newFileName, 0, MAX_PATH);
	GetCurrentDirectoryA(MAX_PATH, newFileName);
	memcpy(newFileName + strlen(newFileName), "\\OpenParrot\\", 12);
	CreateDirectoryA(newFileName, nullptr);
	newFileName[strlen(newFileName)] = 'f';
	CreateDirectoryA(newFileName, nullptr);
	newFileName[strlen(newFileName) - 1] = 'g';
	CreateDirectoryA(newFileName, nullptr);

	hookPort = "COM3";
}, GameID::StarWarsJapEs3XLauncher);

#endif
