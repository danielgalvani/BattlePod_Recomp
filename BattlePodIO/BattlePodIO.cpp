// Windows x64 JVS transport. The caller owns the returned handle.
#define WIN32_LEAN_AND_MEAN
#include "BattlePodIO.h"
#include <cwchar>

static_assert(sizeof(void*) == 8);

// Empty suffix for normal operation, 32 hex digits for isolated tests.
static bool makeName(wchar_t (&name)[80], const wchar_t* prefix, const wchar_t* suffix)
{
    if (!suffix || (*suffix && (wcsnlen_s(suffix, 33) != 32 ||
        wcsspn(suffix, L"0123456789abcdefABCDEF") != 32))) {
        SetLastError(ERROR_INVALID_PARAMETER);
        return false;
    }
    return swprintf_s(name, L"%s%s", prefix, suffix) > 0;
}

extern "C" __declspec(dllexport) HANDLE WINAPI OpenJvsPort(
    const wchar_t* port, const wchar_t* suffix, BOOL overlapped)
{
    wchar_t name[80];
    if (!port || _wcsicmp(port, L"COM3") != 0) {
        SetLastError(ERROR_INVALID_PARAMETER);
        return INVALID_HANDLE_VALUE;
    }
    if (!makeName(name, LR"(\\.\pipe\TeknoParrot_JVS)", suffix))
        return INVALID_HANDLE_VALUE;
    return CreateFileW(name, GENERIC_READ | GENERIC_WRITE, 0, nullptr, OPEN_EXISTING,
        overlapped ? FILE_FLAG_OVERLAPPED : 0, nullptr);
}

// Caller must serialize reads and stop sending requests before discarding a snapshot.
extern "C" __declspec(dllexport) BOOL WINAPI GetJvsPending(HANDLE port, DWORD* bytes)
{
    if (!bytes) {
        SetLastError(ERROR_INVALID_PARAMETER);
        return FALSE;
    }
    return PeekNamedPipe(port, nullptr, 0, nullptr, bytes, nullptr);
}

extern "C" __declspec(dllexport) BOOL WINAPI DiscardJvsInput(HANDLE port)
{
    DWORD pending;
    if (!GetJvsPending(port, &pending)) return FALSE;
    if (!pending) return TRUE;
    OVERLAPPED op{};
    HANDLE event = CreateEventW(nullptr, TRUE, FALSE, nullptr);
    if (!event) return FALSE;
    // Suppress IOCP delivery for this private operation. FileStream owns the
    // completion port and cannot process a native stack OVERLAPPED.
    op.hEvent = reinterpret_cast<HANDLE>(reinterpret_cast<ULONG_PTR>(event) | 1);
    DWORD error = ERROR_SUCCESS;
    while (pending) {
        BYTE data[256];
        DWORD count = 0;
        const DWORD size = pending < sizeof(data) ? pending : static_cast<DWORD>(sizeof(data));
        if (!ReadFile(port, data, size, &count, &op)) {
            error = GetLastError();
            if (error != ERROR_IO_PENDING) break;
            if (!GetOverlappedResult(port, &op, &count, TRUE)) {
                error = GetLastError();
                break;
            }
            error = ERROR_SUCCESS;
        }
        if (!count) {
            error = ERROR_BROKEN_PIPE;
            break;
        }
        pending -= count;
    }
    CloseHandle(event);
    if (error) SetLastError(error);
    return error == ERROR_SUCCESS;
}

extern "C" __declspec(dllexport) BOOL WINAPI GetJvsStatus(const wchar_t* suffix, DWORD* status)
{
    wchar_t name[80];
    if (!status) {
        SetLastError(ERROR_INVALID_PARAMETER);
        return FALSE;
    }
    if (!makeName(name, L"TeknoParrot_JvsState", suffix)) return FALSE;
    HANDLE mapping = OpenFileMappingW(FILE_MAP_READ, FALSE, name);
    if (!mapping) return FALSE;
    auto state = static_cast<const LONG*>(MapViewOfFile(mapping, FILE_MAP_READ, 0, 0, sizeof(LONG)));
    const DWORD error = GetLastError();
    CloseHandle(mapping);
    if (!state) {
        SetLastError(error);
        return FALSE;
    }
    *status = MS_CTS_ON | (*state ? MS_DSR_ON : 0);
    UnmapViewOfFile(state);
    return TRUE;
}
