#define CINTERFACE
#include <StdInc.h>
#include "Utility/InitFunction.h"
#pragma optimize("", off)
#include "d3d9.h"
#include "Utility/GameDetect.h"
#include "Global.h"
#include "FpsLimiter.h"

// Local variables
static bool Windowed = false;
static bool FpsLimiterEnable = false;
static bool MultiScreen = false;
static bool TextureFixEnable = false;

// Prototypes
static HRESULT(WINAPI* g_oldPresent)(IDirect3DDevice9* self, CONST RECT* pSourceRect, CONST RECT* pDestRect, HWND hDestWindowOverride, CONST RGNDATA* pDirtyRegion);
static HRESULT(WINAPI* g_oldReset)(IDirect3DDevice9* self, D3DPRESENT_PARAMETERS* pPresentationParameters);
static HRESULT(WINAPI* g_oldCreateDevice)(IDirect3D9* self, UINT Adapter, D3DDEVTYPE DeviceType, HWND hFocusWindow, DWORD BehaviorFlags, D3DPRESENT_PARAMETERS* pPresentationParameters, IDirect3DDevice9** ppReturnedDeviceInterface);
static HRESULT(WINAPI* g_oldSetTexture)(IDirect3DDevice9* self, DWORD Stage, IDirect3DBaseTexture9* pTexture);
static IDirect3D9* (WINAPI* g_origDirect3DCreate9)(UINT SDKVersion);

static IDirect3DBaseTexture9* g_EmptyTexture = nullptr;

static HRESULT WINAPI PresentWrap(IDirect3DDevice9* self, CONST RECT* pSourceRect, CONST RECT* pDestRect, HWND hDestWindowOverride, CONST RGNDATA* pDirtyRegion);
static HRESULT WINAPI ResetWrap(IDirect3DDevice9* self, D3DPRESENT_PARAMETERS* pPresentationParameters);
static HRESULT WINAPI CreateDeviceWrap(IDirect3D9* self, UINT Adapter, D3DDEVTYPE DeviceType, HWND hFocusWindow, DWORD BehaviorFlags, D3DPRESENT_PARAMETERS* pPresentationParameters, IDirect3DDevice9** ppReturnedDeviceInterface);
static HRESULT WINAPI SetTextureWrap(IDirect3DDevice9* self, DWORD Stage, IDirect3DBaseTexture9* pTexture);
static IDirect3D9* WINAPI Direct3DCreate9Wrap(UINT SDKVersion);

// Functions
template<typename T>
inline T HookVtableFunction(T* functionPtr, T target)
{
	if (*functionPtr == target)
	{
		return nullptr;
	}

	auto old = *functionPtr;
	injector::WriteMemory(functionPtr, target, true);

	return old;
}

// Workaround where fixed function pipelines in some games (like crazy speed)
// freak out because the game clears stage 0 (sets it to NULL) but then
// still tries to use it to modulate color...
static HRESULT CreateEmptyTexture(IDirect3DDevice9* pDevice)
{
	if (g_EmptyTexture)
		return S_OK;

	IDirect3DTexture9* pTexture = nullptr;
	HRESULT hr = pDevice->lpVtbl->CreateTexture(pDevice, 1, 1, 1, 0, D3DFMT_A8R8G8B8, D3DPOOL_MANAGED, &pTexture, nullptr);

	if (SUCCEEDED(hr))
	{
		D3DLOCKED_RECT lockedRect;
		hr = pTexture->lpVtbl->LockRect(pTexture, 0, &lockedRect, nullptr, 0);
		if (SUCCEEDED(hr))
		{
			DWORD* pixel = (DWORD*)lockedRect.pBits;
			*pixel = 0xFFFFFFFF;
			pTexture->lpVtbl->UnlockRect(pTexture, 0);
			g_EmptyTexture = (IDirect3DBaseTexture9*)pTexture;
		}
	}

	return hr;
}

static HRESULT WINAPI SetTextureWrap(IDirect3DDevice9* self, DWORD Stage, IDirect3DBaseTexture9* pTexture)
{
	if (!pTexture)
	{
		if (!g_EmptyTexture)
		{
			CreateEmptyTexture(self);
		}
		return g_oldSetTexture(self, Stage, g_EmptyTexture);
	}

	return g_oldSetTexture(self, Stage, pTexture);
}

// BattlePod: em "borderless" a janela cobre a tela. A imagem fica centralizada na proporção do desenho, com faixas pretas.
void Trace(const char* text);
static bool Borderless = false;
static LONG AspectX = 16, AspectY = 9; // Em ultrawide, a proporção do desenho (BATTLEPOD_RENDER)

static void ReadAspect()
{
	char value[16];
	unsigned width = 0, height = 0;
	const DWORD length = GetEnvironmentVariableA("BATTLEPOD_RENDER", value, sizeof(value));
	if (!length || length >= sizeof(value) || sscanf_s(value, "%ux%u", &width, &height) != 2) return;
	if (!height || width > 8192 || height > 8192 || width * 9 <= height * 16 + 16) return;
	AspectX = (LONG)width;
	AspectY = (LONG)height;
}

static HRESULT PresentCentered(IDirect3DDevice9* self, CONST RECT* source, CONST RECT* dest, HWND window, CONST RGNDATA* dirty)
{
	HWND target = window;
	if (!target)
	{
		D3DDEVICE_CREATION_PARAMETERS created = {};
		self->lpVtbl->GetCreationParameters(self, &created);
		target = created.hFocusWindow;
	}
	RECT client = {};
	GetClientRect(target, &client);
	static LONG tracedWidth = 0;
	if (tracedWidth != client.right)
	{
		tracedWidth = client.right;
		char text[200];
		sprintf_s(text, "video Present janela=%ldx%ld origem=%ld,%ld,%ld,%ld destino=%ld,%ld,%ld,%ld", client.right, client.bottom,
			source ? source->left : -1, source ? source->top : -1, source ? source->right : -1, source ? source->bottom : -1,
			dest ? dest->left : -1, dest ? dest->top : -1, dest ? dest->right : -1, dest ? dest->bottom : -1);
		Trace(text);
	}
	const LONG width = min(client.right, client.bottom * AspectX / AspectY), height = min(client.bottom, client.right * AspectY / AspectX);
	if (!width || !height || (width >= client.right - 1 && height >= client.bottom - 1))
		return g_oldPresent(self, source, dest, window, dirty);
	RECT image;
	image.left = (client.right - width) / 2;
	image.top = (client.bottom - height) / 2;
	image.right = image.left + width;
	image.bottom = image.top + height;
	const HRESULT result = g_oldPresent(self, source, &image, window, dirty);
	if (HDC dc = GetDC(target))
	{
		ExcludeClipRect(dc, image.left, image.top, image.right, image.bottom);
		PatBlt(dc, 0, 0, client.right, client.bottom, BLACKNESS);
		ReleaseDC(target, dc);
	}
	return result;
}

// BattlePod: em "fullscreen" o DirectX assume o monitor (modo exclusivo) na resolução atual da tela.
// O jogo continua achando que está em janela; só o dispositivo muda. Se o DirectX recusar, fica como borderless.
static bool Exclusive = false;       // Pedido no menu
static bool ExclusiveActive = false; // Aceito pelo DirectX
static IDirect3DSurface9* FrameCopy = nullptr;

static bool MakeExclusive(const D3DPRESENT_PARAMETERS& game, D3DPRESENT_PARAMETERS& screen)
{
	DEVMODEW current = {};
	current.dmSize = sizeof(current);
	if (!EnumDisplaySettingsW(nullptr, ENUM_CURRENT_SETTINGS, &current)) return false;
	if (game.BackBufferWidth > current.dmPelsWidth || game.BackBufferHeight > current.dmPelsHeight) return false;
	screen = game;
	screen.Windowed = FALSE;
	screen.BackBufferWidth = current.dmPelsWidth;
	screen.BackBufferHeight = current.dmPelsHeight;
	screen.FullScreen_RefreshRateInHz = current.dmDisplayFrequency;
	screen.BackBufferCount = 1;
	screen.SwapEffect = D3DSWAPEFFECT_DISCARD;
	return true;
}

static void ReleaseFrameCopy()
{
	if (FrameCopy) FrameCopy->lpVtbl->Release(FrameCopy);
	FrameCopy = nullptr;
}

// O Windows deixa a janela exclusiva por cima de tudo mesmo sem foco. Ao trocar de programa, ela é minimizada.
// Só depois de já ter tido o foco: na abertura o launcher pode estar na frente.
static void MinimizeWithoutFocus(IDirect3DDevice9* self)
{
	static bool focused = false;
	static ULONGLONG lostAt = 0;
	DWORD process = 0;
	GetWindowThreadProcessId(GetForegroundWindow(), &process);
	if (process == GetCurrentProcessId())
	{
		focused = true;
		lostAt = 0;
		return;
	}
	if (!focused) return;
	if (!lostAt) lostAt = GetTickCount64();
	if (GetTickCount64() - lostAt < 200) return; // Ignora trocas passageiras
	focused = false;
	lostAt = 0;
	D3DDEVICE_CREATION_PARAMETERS created = {};
	self->lpVtbl->GetCreationParameters(self, &created);
	ShowWindowAsync(created.hFocusWindow, SW_SHOWMINNOACTIVE);
	Trace("video sem foco: minimizado");
}

// No modo exclusivo o Present não recorta nem amplia: a imagem é copiada e ampliada antes, na proporção do desenho e com faixas pretas.
static HRESULT PresentExclusive(IDirect3DDevice9* self, CONST RECT* source)
{
	MinimizeWithoutFocus(self);
	IDirect3DSurface9* back = nullptr;
	if (SUCCEEDED(self->lpVtbl->GetBackBuffer(self, 0, 0, D3DBACKBUFFER_TYPE_MONO, &back)))
	{
		D3DSURFACE_DESC screen = {}, copy = {};
		back->lpVtbl->GetDesc(back, &screen);
		RECT from = { 0, 0, (LONG)screen.Width, (LONG)screen.Height };
		if (source) from = *source;
		const LONG width = min((LONG)screen.Width, (LONG)screen.Height * AspectX / AspectY), height = min((LONG)screen.Height, (LONG)screen.Width * AspectY / AspectX);
		RECT image;
		image.left = ((LONG)screen.Width - width) / 2;
		image.top = ((LONG)screen.Height - height) / 2;
		image.right = image.left + width;
		image.bottom = image.top + height;
		if (FrameCopy) FrameCopy->lpVtbl->GetDesc(FrameCopy, &copy);
		if (copy.Width != (UINT)(from.right - from.left) || copy.Height != (UINT)(from.bottom - from.top))
		{
			ReleaseFrameCopy();
			self->lpVtbl->CreateRenderTarget(self, from.right - from.left, from.bottom - from.top, screen.Format, D3DMULTISAMPLE_NONE, 0, FALSE, &FrameCopy, nullptr);
		}
		if (FrameCopy && SUCCEEDED(self->lpVtbl->StretchRect(self, back, &from, FrameCopy, nullptr, D3DTEXF_NONE)))
		{
			self->lpVtbl->ColorFill(self, back, nullptr, 0xFF000000);
			self->lpVtbl->StretchRect(self, FrameCopy, nullptr, back, &image, D3DTEXF_LINEAR);
		}
		back->lpVtbl->Release(back);
	}
	return g_oldPresent(self, nullptr, nullptr, nullptr, nullptr);
}

static HRESULT WINAPI PresentWrap(IDirect3DDevice9* self, CONST RECT* pSourceRect, CONST RECT* pDestRect, HWND hDestWindowOverride, CONST RGNDATA* pDirtyRegion)
{
	if (FpsLimiterEnable)
		FpsLimiter();

	if (ExclusiveActive)
		return PresentExclusive(self, pSourceRect);
	if (Borderless)
		return PresentCentered(self, pSourceRect, pDestRect, hDestWindowOverride, pDirtyRegion);

	return g_oldPresent(self, pSourceRect, pDestRect, hDestWindowOverride, pDirtyRegion);
}

// BattlePod: registra a resolução em que o jogo realmente desenha.
static void TraceBackBuffer(const char* origin, const D3DPRESENT_PARAMETERS* p, HRESULT result)
{
	RECT client = {};
	if (p->hDeviceWindow) GetClientRect(p->hDeviceWindow, &client);
	char text[160];
	sprintf_s(text, "video %s %ux%u janela=%ldx%ld efeito=%d %s %uHz hr=%08lX", origin, p->BackBufferWidth, p->BackBufferHeight,
		client.right, client.bottom, p->SwapEffect, p->Windowed ? "janela" : "exclusivo", p->FullScreen_RefreshRateInHz, result);
	Trace(text);
}

static HRESULT WINAPI ResetWrap(IDirect3DDevice9* self, D3DPRESENT_PARAMETERS* pPresentationParameters)
{

	if (Windowed)
	{
		pPresentationParameters->Windowed = TRUE;
		pPresentationParameters->FullScreen_RefreshRateInHz = 0;
	}

	if (GameDetect::currentGame == GameID::TroubleWitches)
		pPresentationParameters->BackBufferFormat = D3DFMT_A8R8G8B8; // TODO: query current desktop format and use it


	if (g_EmptyTexture)
	{
		g_EmptyTexture->lpVtbl->Release(g_EmptyTexture);
		g_EmptyTexture = nullptr;
	}

	ReleaseFrameCopy();
	D3DPRESENT_PARAMETERS screen;
	if (ExclusiveActive && MakeExclusive(*pPresentationParameters, screen))
	{
		// Sem foco o DirectX recusa por enquanto; o próprio jogo tenta de novo.
		const HRESULT exclusive = g_oldReset(self, &screen);
		static HRESULT traced = S_FALSE;
		if (exclusive != traced) TraceBackBuffer("Reset", &screen, exclusive);
		traced = exclusive;
		return exclusive;
	}
	ExclusiveActive = false;
	const HRESULT hr = g_oldReset(self, pPresentationParameters);
	TraceBackBuffer("Reset", pPresentationParameters, hr);
	return hr;
}

// BattlePod: ultrawide. As duas câmeras do jogo cobrem 90 graus para cada lado, mas o mapa que as junta só mostra 60.
// O mapa é uma textura de 1920x1080 em que cada ponto diz de onde vem a imagem: horizontal em B + G/256 e vertical em R + A/256.
// O miolo 16:9 continua igual ao original; as laterais novas seguem a mesma geometria, até a proporção escolhida.
static const UINT WarpWidth = 1920, WarpHeight = 1080, WarpHalf = WarpWidth / 2;
static const GUID WarpDone = { 0x5b0e7a31, 0x3c1d, 0x4f5a, { 0x9a, 0x42, 0x61, 0x0f, 0x7e, 0x25, 0xd4, 0x18 } };
static HRESULT(WINAPI* g_oldDrawPrimitive)(IDirect3DDevice9* self, D3DPRIMITIVETYPE type, UINT start, UINT count);

static bool IsUltrawide()
{
	return AspectX != 16 || AspectY != 9;
}

static float WarpRead(BYTE high, BYTE low)
{
	return (high + low / 256.0f) / 255.0f;
}

static void WarpWrite(float value, BYTE& high, BYTE& low)
{
	const float scaled = min(max(value, 0.0f), 1.0f) * 255.0f;
	const int whole = min((int)scaled, 254);
	high = (BYTE)whole;
	low = (BYTE)min((int)((scaled - whole) * 256.0f + 0.5f), 255);
}

static bool ExtendWarpMap(IDirect3DTexture9* map)
{
	D3DLOCKED_RECT locked = {};
	if (FAILED(map->lpVtbl->LockRect(map, 0, &locked, nullptr, 0))) return false;
	const float wider = (float)AspectX / AspectY / (16.0f / 9.0f);
	const float scale = 3.986f; // Do shader do jogo: posição na câmera = valor * 3,986 - 1
	// Distância lateral, no plano da imagem, de um ponto da câmera esquerda.
	auto side = [&](float value) { return tanf(0.7853982f - atanf(value * scale - 1.0f)); };
	BYTE original[WarpWidth * 4];
	for (UINT y = 0; y < WarpHeight; y++)
	{
		BYTE* row = (BYTE*)locked.pBits + y * locked.Pitch;
		memcpy(original, row, sizeof(original));
		auto horizontal = [&](UINT x) { return WarpRead(original[x * 4], original[x * 4 + 1]); };
		auto vertical = [&](UINT x) { return WarpRead(original[x * 4 + 2], original[x * 4 + 3]); };
		const float edge = side(horizontal(0)), slope = (edge - side(horizontal(32))) / 32;
		for (UINT x = 0; x < WarpHalf; x++) // Do centro para fora, nas duas metades
		{
			const float distance = (x + 0.5f) * wider - 0.5f;
			for (int right = 0; right < 2; right++)
			{
				float h, v;
				if (distance <= WarpHalf - 1)
				{
					const UINT near0 = (UINT)max(distance, 0.0f), far0 = min(near0 + 1, WarpHalf - 1);
					const float part = max(distance, 0.0f) - near0;
					const UINT a = right ? WarpHalf + near0 : WarpHalf - 1 - near0, b = right ? WarpHalf + far0 : WarpHalf - 1 - far0;
					h = horizontal(a) + (horizontal(b) - horizontal(a)) * part;
					v = vertical(a) + (vertical(b) - vertical(a)) * part;
				}
				else
				{
					const float outside = edge + slope * (distance - (WarpHalf - 1));
					h = (tanf(0.7853982f - atanf(outside)) + 1.0f) / scale;
					if (right) h = horizontal(0) + horizontal(WarpWidth - 1) - h; // A câmera direita é o espelho da esquerda
					v = 0.5f + (vertical(right ? WarpWidth - 1 : 0) - 0.5f) * (1.0f + edge) / (1.0f + outside);
				}
				BYTE* pixel = row + (right ? WarpHalf + x : WarpHalf - 1 - x) * 4;
				WarpWrite(h, pixel[0], pixel[1]);
				WarpWrite(v, pixel[2], pixel[3]);
			}
		}
	}
	map->lpVtbl->UnlockRect(map, 0);
	return true;
}

static IDirect3DTexture9* WarpTexture(IDirect3DDevice9* self, DWORD stage, D3DFORMAT format)
{
	IDirect3DBaseTexture9* base = nullptr;
	if (FAILED(self->lpVtbl->GetTexture(self, stage, &base)) || !base) return nullptr;
	D3DSURFACE_DESC desc = {};
	if (base->lpVtbl->GetType(base) == D3DRTYPE_TEXTURE) ((IDirect3DTexture9*)base)->lpVtbl->GetLevelDesc((IDirect3DTexture9*)base, 0, &desc);
	if (desc.Width == WarpWidth && desc.Height == WarpHeight && desc.Format == format && !(desc.Usage & D3DUSAGE_RENDERTARGET))
		return (IDirect3DTexture9*)base;
	base->lpVtbl->Release(base);
	return nullptr;
}

// A passada final desenha um retângulo com a imagem no estágio 0, o mapa no 1 e uma máscara DXT1 no 2.
static HRESULT WINAPI DrawPrimitiveWrap(IDirect3DDevice9* self, D3DPRIMITIVETYPE type, UINT start, UINT count)
{
	if (count == 2)
	{
		if (IDirect3DTexture9* mask = WarpTexture(self, 2, D3DFMT_DXT1))
		{
			mask->lpVtbl->Release(mask);
			if (IDirect3DTexture9* map = WarpTexture(self, 1, D3DFMT_A8R8G8B8))
			{
				BYTE done = 1;
				DWORD size = sizeof(done);
				if (map->lpVtbl->GetPrivateData(map, WarpDone, &done, &size) == D3DERR_NOTFOUND)
				{
					map->lpVtbl->SetPrivateData(map, WarpDone, &done, sizeof(done), 0);
					Trace(ExtendWarpMap(map) ? "ultrawide: laterais abertas" : "FALHA ao abrir as laterais do ultrawide");
				}
				map->lpVtbl->Release(map);
			}
		}
	}
	return g_oldDrawPrimitive(self, type, start, count);
}
static HRESULT WINAPI CreateDeviceWrap(IDirect3D9* self, UINT Adapter, D3DDEVTYPE DeviceType, HWND hFocusWindow, DWORD BehaviorFlags, D3DPRESENT_PARAMETERS* pPresentationParameters, IDirect3DDevice9** ppReturnedDeviceInterface)
{
	if (IsUltrawide())
		BehaviorFlags &= ~D3DCREATE_PUREDEVICE; // No modo puro o DirectX não informa as texturas em uso


	if (Windowed || GameDetect::currentGame == GameID::ElevatorActionDeathParade && !MultiScreen)
	{
		pPresentationParameters->Windowed = TRUE;
		pPresentationParameters->FullScreen_RefreshRateInHz = 0;
	}

	if (GameDetect::currentGame == GameID::TroubleWitches)
		pPresentationParameters->BackBufferFormat = D3DFMT_A8R8G8B8; // TODO: query current desktop format and use it

	if (GameDetect::currentGame == GameID::CrazySpeed)
	{
		pPresentationParameters->BackBufferFormat = D3DFMT_X8R8G8B8;
	}

	HRESULT hr = E_FAIL;
	D3DPRESENT_PARAMETERS screen;
	if (Exclusive && MakeExclusive(*pPresentationParameters, screen))
	{
		hr = g_oldCreateDevice(self, Adapter, DeviceType, hFocusWindow, BehaviorFlags, &screen, ppReturnedDeviceInterface);
		TraceBackBuffer("CreateDevice", &screen, hr);
		ExclusiveActive = SUCCEEDED(hr);
	}
	if (!ExclusiveActive)
	{
		hr = g_oldCreateDevice(self, Adapter, DeviceType, hFocusWindow, BehaviorFlags, pPresentationParameters, ppReturnedDeviceInterface);
		TraceBackBuffer("CreateDevice", pPresentationParameters, hr);
	}

	if (*ppReturnedDeviceInterface)
	{
		if (Windowed || GameDetect::currentGame == GameID::TroubleWitches)
		{
			auto old1 = HookVtableFunction(&(*ppReturnedDeviceInterface)->lpVtbl->Reset, ResetWrap);
			g_oldReset = (old1) ? old1 : g_oldReset;
		}

		if (FpsLimiterEnable || Borderless)
		{
			auto old2 = HookVtableFunction(&(*ppReturnedDeviceInterface)->lpVtbl->Present, PresentWrap);
			g_oldPresent = (old2) ? old2 : g_oldPresent;
		}

		if (IsUltrawide())
		{
			auto old4 = HookVtableFunction(&(*ppReturnedDeviceInterface)->lpVtbl->DrawPrimitive, DrawPrimitiveWrap);
			g_oldDrawPrimitive = (old4) ? old4 : g_oldDrawPrimitive;
		}

		if (TextureFixEnable)
		{
			auto old3 = HookVtableFunction(&(*ppReturnedDeviceInterface)->lpVtbl->SetTexture, SetTextureWrap);
			g_oldSetTexture = (old3) ? old3 : g_oldSetTexture;
		}
	}

	return hr;
}

static IDirect3D9* WINAPI Direct3DCreate9Wrap(UINT SDKVersion)
{
	auto d3d9 = g_origDirect3DCreate9(SDKVersion);
	if (!d3d9)
		return nullptr;

	auto old = HookVtableFunction(&d3d9->lpVtbl->CreateDevice, CreateDeviceWrap);
	g_oldCreateDevice = (old) ? old : g_oldCreateDevice;

	return d3d9;
}

static void InitD3D9WindowHook()
{
	MH_Initialize();
	MH_CreateHookApi(L"d3d9.dll", "Direct3DCreate9", Direct3DCreate9Wrap, (void**)&g_origDirect3DCreate9);
	MH_EnableHook(MH_ALL_HOOKS);
}

static InitFunction initFunc([]()
{
	if (GameDetect::currentGame == GameID::BG4 || GameDetect::currentGame == GameID::BG4_Eng || GameDetect::currentGame == GameID::JLeague || GameDetect::currentGame == GameID::TER || GameDetect::currentGame == GameID::RumbleFish2 || GameDetect::currentGame == GameID::DirtyDrivin || GameDetect::currentGame == GameID::Friction)
		return;
	if (GameDetect::currentGame == GameID::CrazySpeed)
	{
		// This will fix the rearview mirror being fully white
		TextureFixEnable = true;
	}

	char mode[16];
	const DWORD modeLength = GetEnvironmentVariableA("BATTLEPOD_MODE", mode, sizeof(mode));
	Exclusive = modeLength && modeLength < sizeof(mode) && strcmp(mode, "fullscreen") == 0;
	Borderless = Exclusive || (modeLength && modeLength < sizeof(mode) && strcmp(mode, "borderless") == 0);

	ReadAspect();
	Windowed = true; // O modo escolhido no menu é aplicado sobre a janela

	if (Windowed || FpsLimiterEnable || TextureFixEnable || GameDetect::currentGame == GameID::TroubleWitches || GameDetect::currentGame == GameID::ElevatorActionDeathParade && !MultiScreen)
		InitD3D9WindowHook();
});
#pragma optimize("", on)
