#pragma once
#include "BattlePodIO.h"
#include <cwchar>
#include <cstring>
#include <type_traits>

// Explicit, single-owner Win32-compatible calls for one virtual port.
// The caller serializes operations. No global Windows APIs are changed.
template<class Owner>
class WinSerial {
    static inline JvsSerial state{};
    static inline wchar_t channel[33]{};
    static BOOL fail(DWORD code) { SetLastError(code); return FALSE; }
    static bool valid(HANDLE h) {
        return (h && h == state.port) || fail(ERROR_INVALID_HANDLE);
    }
public:
    static BOOL SelectChannel(const wchar_t* id) {
        if (state.port) return fail(ERROR_BUSY);
        if (!id || (*id && (wcsnlen_s(id, 33) != 32 ||
            wcsspn(id, L"0123456789abcdefABCDEF") != 32))) return fail(ERROR_INVALID_PARAMETER);
        return wcscpy_s(channel, id) == 0;
    }
    static HANDLE WINAPI CreateFileW(LPCWSTR name, DWORD access, DWORD share,
        LPSECURITY_ATTRIBUTES security, DWORD disposition, DWORD flags, HANDLE file) {
        if (!name || (_wcsicmp(name,L"COM3") && _wcsicmp(name,LR"(\\.\COM3)"))) {
            SetLastError(ERROR_FILE_NOT_FOUND);
            return INVALID_HANDLE_VALUE;
        }
        if (state.port || access != (GENERIC_READ | GENERIC_WRITE) || share || security ||
            disposition != OPEN_EXISTING || (flags & ~FILE_ATTRIBUTE_NORMAL) || file) {
            SetLastError(state.port ? ERROR_SHARING_VIOLATION : ERROR_INVALID_PARAMETER);
            return INVALID_HANDLE_VALUE;
        }
        HANDLE h = OpenJvsPort(L"COM3", channel, TRUE);
        if (h == INVALID_HANDLE_VALUE) return h;
        JvsSerial next{};
        if (!InitJvsSerial(h, &next, sizeof(next))) {
            DWORD error = GetLastError();
            ::CloseHandle(h);
            SetLastError(error);
            return INVALID_HANDLE_VALUE;
        }
        next.timeouts = {0,0,2000,0,2000};
        state = next;
        return h;
    }
    static HANDLE WINAPI CreateFileA(LPCSTR name, DWORD access, DWORD share,
        LPSECURITY_ATTRIBUTES security, DWORD disposition, DWORD flags, HANDLE file) {
        const bool match = name && (!_stricmp(name,"COM3") || !_stricmp(name,R"(\\.\COM3)"));
        return CreateFileW(match ? L"COM3" : nullptr, access, share, security, disposition, flags, file);
    }
    static BOOL WINAPI GetCommState(HANDLE h, LPDCB line) {
        return valid(h) && GetJvsState(&state, line);
    }
    static BOOL WINAPI SetCommState(HANDLE h, LPDCB line) {
        return valid(h) && SetJvsState(&state, line);
    }
    static BOOL WINAPI SetCommTimeouts(HANDLE h, LPCOMMTIMEOUTS t) {
        return valid(h) && SetJvsTimeouts(&state, t);
    }
    static BOOL WINAPI ClearCommError(HANDLE h, LPDWORD errors, LPCOMSTAT status) {
        return valid(h) && GetJvsCommStatus(&state, errors, status);
    }
    static BOOL WINAPI GetCommModemStatus(HANDLE h, LPDWORD value) {
        return valid(h) && GetJvsStatus(channel, value);
    }
    static BOOL WINAPI PurgeComm(HANDLE h, DWORD flags) {
        if (!valid(h)) return FALSE;
        if (!flags || (flags & ~(PURGE_RXCLEAR | PURGE_TXCLEAR | PURGE_RXABORT | PURGE_TXABORT)))
            return fail(ERROR_INVALID_PARAMETER);
        // Synchronous API, no buffered writes or outstanding requests.
        return !(flags & PURGE_RXCLEAR) || DiscardJvsInput(h);
    }
    static BOOL WINAPI ReadFile(HANDLE h, LPVOID buffer, DWORD size, LPDWORD n, LPOVERLAPPED op) {
        if (!valid(h)) return FALSE;
        if (op || !n || !buffer) return fail(ERROR_INVALID_PARAMETER);
        *n = 0;
        if (!size) return TRUE;
        const auto& t = state.timeouts;
        if (t.ReadIntervalTimeout == MAXDWORD && !t.ReadTotalTimeoutConstant && !t.ReadTotalTimeoutMultiplier) {
            DWORD ready;
            if (!GetJvsPending(h, &ready)) return FALSE;
            if (!ready) return TRUE;
            if (size > ready) size = ready;
        }
        auto bounded = state;
        if (!t.ReadTotalTimeoutConstant && !t.ReadTotalTimeoutMultiplier)
            bounded.timeouts.ReadTotalTimeoutConstant = 2000;
        if (ReadJvsTimed(&bounded, static_cast<BYTE*>(buffer), size, n)) return TRUE;
        return GetLastError() == ERROR_TIMEOUT;
    }
    static BOOL WINAPI WriteFile(HANDLE h, LPCVOID buffer, DWORD size, LPDWORD n, LPOVERLAPPED op) {
        if (!valid(h)) return FALSE;
        if (op || !n || !buffer) return fail(ERROR_INVALID_PARAMETER);
        *n = 0;
        if (!size) return TRUE;
        auto bounded = state;
        if (!bounded.timeouts.WriteTotalTimeoutMultiplier && !bounded.timeouts.WriteTotalTimeoutConstant)
            bounded.timeouts.WriteTotalTimeoutConstant = 2000;
        return WriteJvsTimed(&bounded, static_cast<const BYTE*>(buffer), size, n);
    }
    static BOOL WINAPI CloseHandle(HANDLE h) {
        if (!valid(h) || !::CloseHandle(h)) return FALSE;
        state = {};
        return TRUE;
    }
};
