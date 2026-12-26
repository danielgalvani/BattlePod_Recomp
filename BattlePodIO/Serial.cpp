// Per-open serial metadata. The owner serializes access and closes the
// transport separately. The named pipe itself has no UART clock.
#define WIN32_LEAN_AND_MEAN
#include "WinSerial.h"

extern "C" __declspec(dllexport) const JvsWin32* WINAPI GetJvsWin32(DWORD size) {
    if (size != sizeof(JvsWin32)) {
        SetLastError(ERROR_INVALID_PARAMETER);
        return nullptr;
    }
    using Port = WinSerial<struct Com3>;
    static const JvsWin32 api{
        Port::SelectChannel, Port::CreateFileA, Port::CreateFileW,
        Port::GetCommState, Port::SetCommState, Port::SetCommTimeouts,
        Port::GetCommModemStatus, Port::ClearCommError, Port::PurgeComm,
        Port::ReadFile, Port::WriteFile, Port::CloseHandle
    };
    return &api;
}

#define API extern "C" __declspec(dllexport) BOOL WINAPI

static BOOL invalid() {
    SetLastError(ERROR_INVALID_PARAMETER);
    return FALSE;
}

API InitJvsSerial(HANDLE port, JvsSerial* s, DWORD size) {
    if (!s || size != sizeof(*s)) return invalid();
    DWORD available;
    if (!GetJvsPending(port, &available)) return FALSE;
    *s = {};
    s->port = port;
    s->line.DCBlength = sizeof(DCB);
    s->line.BaudRate = CBR_115200;
    s->line.fBinary = TRUE;
    s->line.ByteSize = 8;
    return TRUE;
}

API SetJvsState(JvsSerial* s, const DCB* line) {
    if (!s || !line || line->DCBlength != sizeof(DCB) || !line->BaudRate ||
        !line->fBinary || line->ByteSize < 5 || line->ByteSize > 8 ||
        line->Parity > SPACEPARITY || line->StopBits > TWOSTOPBITS ||
        (line->ByteSize == 5 && line->StopBits == TWOSTOPBITS) ||
        (line->ByteSize != 5 && line->StopBits == ONE5STOPBITS)) return invalid();
    s->line = *line;
    return TRUE;
}

API GetJvsState(const JvsSerial* s, DCB* line) {
    if (!s || !line) return invalid();
    *line = s->line;
    return TRUE;
}

API SetJvsTimeouts(JvsSerial* s, const COMMTIMEOUTS* t) {
    if (!s || !t || (t->ReadIntervalTimeout == MAXDWORD &&
        t->ReadTotalTimeoutMultiplier == MAXDWORD &&
        t->ReadTotalTimeoutConstant == MAXDWORD)) return invalid();
    s->timeouts = *t;
    return TRUE;
}

API GetJvsTimeouts(const JvsSerial* s, COMMTIMEOUTS* t) {
    if (!s || !t) return invalid();
    *t = s->timeouts;
    return TRUE;
}

// One overlapped operation with a finite total deadline.
static BOOL transfer(const JvsSerial* s, BYTE* dest, const BYTE* src, DWORD size, DWORD* count) {
    if (!s || (!dest && !src) || !size || !count) return invalid();
    *count = 0;
    const auto& t = s->timeouts;
    const ULONGLONG factor = dest ? t.ReadTotalTimeoutMultiplier : t.WriteTotalTimeoutMultiplier;
    const ULONGLONG ms = factor * size + (dest ? t.ReadTotalTimeoutConstant : t.WriteTotalTimeoutConstant);
    if (!ms || ms >= INFINITE) return invalid();
    OVERLAPPED op{};
    HANDLE event = CreateEventW(nullptr, TRUE, FALSE, nullptr);
    if (!event) return FALSE;
    // The managed stream owns the completion port.
    op.hEvent = reinterpret_cast<HANDLE>(reinterpret_cast<ULONG_PTR>(event) | 1);
    DWORD error = ERROR_SUCCESS;
    BOOL done = dest ? ReadFile(s->port, dest, size, count, &op)
                     : WriteFile(s->port, src, size, count, &op);
    if (!done) {
        error = GetLastError();
        if (error == ERROR_IO_PENDING) {
            DWORD wait = WaitForSingleObject(event, static_cast<DWORD>(ms));
            DWORD reason = wait == WAIT_TIMEOUT ? ERROR_TIMEOUT : GetLastError();
            if (wait != WAIT_OBJECT_0) CancelIoEx(s->port, &op);
            // Drain even if completion raced with cancellation.
            if (GetOverlappedResult(s->port, &op, count, TRUE)) error = ERROR_SUCCESS;
            else {
                error = GetLastError();
                if (error == ERROR_OPERATION_ABORTED && wait != WAIT_OBJECT_0) error = reason;
            }
        }
    }
    CloseHandle(event);
    if (error) SetLastError(error);
    return error == ERROR_SUCCESS;
}

API ReadJvsTimed(const JvsSerial* s, BYTE* data, DWORD size, DWORD* count) {
    return transfer(s, data, nullptr, size, count);
}

API WriteJvsTimed(const JvsSerial* s, const BYTE* data, DWORD size, DWORD* count) {
    return transfer(s, nullptr, data, size, count);
}

API SetJvsMask(JvsSerial* s, DWORD mask) {
    if (!s) return invalid();
    s->mask = mask;
    return TRUE;
}

API GetJvsMask(const JvsSerial* s, DWORD* mask) {
    if (!s || !mask) return invalid();
    *mask = s->mask;
    return TRUE;
}

API SetupJvsQueues(JvsSerial* s, DWORD rx, DWORD tx) {
    if (!s) return invalid();
    s->rxHint = rx;
    s->txHint = tx;
    return TRUE;
}

API GetJvsCommStatus(const JvsSerial* s, DWORD* errors, COMSTAT* status) {
    if (!s) return invalid();
    DWORD available;
    if (!GetJvsPending(s->port, &available)) return FALSE;
    if (errors) *errors = 0;
    if (status) {
        *status = {};
        status->cbInQue = available;
    }
    return TRUE;
}
