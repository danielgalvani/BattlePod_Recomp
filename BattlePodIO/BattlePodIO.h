#pragma once
#include <windows.h>

struct JvsSerial {
    HANDLE port;
    DCB line;
    COMMTIMEOUTS timeouts;
    DWORD mask;
    DWORD rxHint;
    DWORD txHint;
};

#ifdef BATTLEPOD_BUILD
#define BP_EXPORT __declspec(dllexport)
#else
#define BP_EXPORT __declspec(dllimport)
#endif
struct JvsWin32 {
    BOOL (*SelectChannel)(const wchar_t*);
    decltype(&::CreateFileA) CreateFileA;
    decltype(&::CreateFileW) CreateFileW;
    decltype(&::GetCommState) GetCommState;
    decltype(&::SetCommState) SetCommState;
    decltype(&::SetCommTimeouts) SetCommTimeouts;
    decltype(&::GetCommModemStatus) GetCommModemStatus;
    decltype(&::ClearCommError) ClearCommError;
    decltype(&::PurgeComm) PurgeComm;
    decltype(&::ReadFile) ReadFile;
    decltype(&::WriteFile) WriteFile;
    decltype(&::CloseHandle) CloseHandle;
};
extern "C" {
BP_EXPORT const JvsWin32* WINAPI GetJvsWin32(DWORD size);
BP_EXPORT HANDLE WINAPI OpenJvsPort(const wchar_t*, const wchar_t*, BOOL);
BP_EXPORT BOOL WINAPI GetJvsPending(HANDLE, DWORD*);
BP_EXPORT BOOL WINAPI DiscardJvsInput(HANDLE);
BP_EXPORT BOOL WINAPI GetJvsStatus(const wchar_t*, DWORD*);
BP_EXPORT BOOL WINAPI InitJvsSerial(HANDLE, JvsSerial*, DWORD);
BP_EXPORT BOOL WINAPI SetJvsState(JvsSerial*, const DCB*);
BP_EXPORT BOOL WINAPI GetJvsState(const JvsSerial*, DCB*);
BP_EXPORT BOOL WINAPI SetJvsTimeouts(JvsSerial*, const COMMTIMEOUTS*);
BP_EXPORT BOOL WINAPI GetJvsTimeouts(const JvsSerial*, COMMTIMEOUTS*);
BP_EXPORT BOOL WINAPI ReadJvsTimed(const JvsSerial*, BYTE*, DWORD, DWORD*);
BP_EXPORT BOOL WINAPI WriteJvsTimed(const JvsSerial*, const BYTE*, DWORD, DWORD*);
BP_EXPORT BOOL WINAPI SetJvsMask(JvsSerial*, DWORD);
BP_EXPORT BOOL WINAPI GetJvsMask(const JvsSerial*, DWORD*);
BP_EXPORT BOOL WINAPI SetupJvsQueues(JvsSerial*, DWORD, DWORD);
BP_EXPORT BOOL WINAPI GetJvsCommStatus(const JvsSerial*, DWORD*, COMSTAT*);
}
#undef BP_EXPORT
