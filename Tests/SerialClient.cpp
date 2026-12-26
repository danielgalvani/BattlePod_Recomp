#define WIN32_LEAN_AND_MEAN
#include "../BattlePodIO/BattlePodIO.h"
#include <cstdio>
#include <cstring>
#include <cwchar>
#include <type_traits>

#define CHECK(expr) do { if (!(expr)) { std::fprintf(stderr, "line %d: %s (Win32 %lu)\n", __LINE__, #expr, GetLastError()); return 1; } } while (false)

template<size_t N, size_t M>
static bool exchange(const JvsSerial& serial, const BYTE (&request)[N], const BYTE (&expected)[M]) {
    DWORD n = 0;
    if (!WriteJvsTimed(&serial, request, N, &n) || n != N) return false;
    BYTE data[M]{};
    DWORD used = 0;
    while (used < M) {
        if (!ReadJvsTimed(&serial, data + used, static_cast<DWORD>(M) - used, &n) || !n) return false;
        used += n;
    }
    return std::memcmp(data, expected, M) == 0;
}

// A private pipe with a stalled reader forces the write deadline to expire.
static int stalledReader(const wchar_t* suffix) {
    wchar_t name[100]{};
    CHECK(swprintf_s(name, LR"(\\.\pipe\BattlePodFlow_%s)", suffix) > 0);
    HANDLE reader = CreateNamedPipeW(name, PIPE_ACCESS_INBOUND | FILE_FLAG_FIRST_PIPE_INSTANCE,
        PIPE_TYPE_BYTE | PIPE_REJECT_REMOTE_CLIENTS, 1, 0, 1024, 0, nullptr);
    CHECK(reader != INVALID_HANDLE_VALUE);
    HANDLE writer = CreateFileW(name, GENERIC_WRITE, 0, nullptr, OPEN_EXISTING, FILE_FLAG_OVERLAPPED, nullptr);
    CHECK(writer != INVALID_HANDLE_VALUE);
    CHECK(ConnectNamedPipe(reader, nullptr) || GetLastError() == ERROR_PIPE_CONNECTED);
    JvsSerial serial{};
    serial.port = writer;
    serial.timeouts.WriteTotalTimeoutConstant = 30;
    static const BYTE data[65536]{};
    DWORD count = 0;
    CHECK(!WriteJvsTimed(&serial, data, sizeof(data), &count) && GetLastError() == ERROR_TIMEOUT);
    CHECK(CloseHandle(writer));
    CHECK(CloseHandle(reader));
    std::puts("Write deadline OK");
    return 0;
}

using Port = JvsWin32;
#define VERIFY_SIGNATURE(name) static_assert(std::is_same_v<decltype(Port::name), decltype(&::name)>)
VERIFY_SIGNATURE(CreateFileA);
VERIFY_SIGNATURE(CreateFileW);
VERIFY_SIGNATURE(GetCommState);
VERIFY_SIGNATURE(SetCommState);
VERIFY_SIGNATURE(SetCommTimeouts);
VERIFY_SIGNATURE(GetCommModemStatus);
VERIFY_SIGNATURE(ClearCommError);
VERIFY_SIGNATURE(PurgeComm);
VERIFY_SIGNATURE(ReadFile);
VERIFY_SIGNATURE(WriteFile);
VERIFY_SIGNATURE(CloseHandle);

static int winTest(const wchar_t* suffix, bool wide) {
    CHECK(!GetJvsWin32(0));
    const auto* api = GetJvsWin32(sizeof(JvsWin32));
    CHECK(api && api->SelectChannel(suffix));
    constexpr DWORD rw = GENERIC_READ | GENERIC_WRITE;
    CHECK(api->CreateFileA("COM4",rw,0,nullptr,OPEN_EXISTING,0,nullptr) == INVALID_HANDLE_VALUE);
    const HANDLE h = wide ?
        api->CreateFileW(LR"(\\.\COM3)",rw,0,nullptr,OPEN_EXISTING,FILE_ATTRIBUTE_NORMAL,nullptr) :
        api->CreateFileA("COM3",rw,0,nullptr,OPEN_EXISTING,0,nullptr);
    CHECK(h != INVALID_HANDLE_VALUE);
    CHECK(api->CreateFileA("COM3",rw,0,nullptr,OPEN_EXISTING,0,nullptr) == INVALID_HANDLE_VALUE);
    CHECK(GetLastError() == ERROR_SHARING_VIOLATION);
    DCB d{};
    d.DCBlength = sizeof(d);
    CHECK(api->GetCommState(h,&d));
    d.BaudRate = CBR_115200;
    CHECK(api->SetCommState(h,&d));
    COMMTIMEOUTS t{MAXDWORD,0,0,0,0};
    CHECK(api->SetCommTimeouts(h,&t));
    BYTE data[32]{};
    DWORD n = 1, status = 0;
    CHECK(api->ReadFile(h,data,sizeof(data),&n,nullptr) && n == 0);
    CHECK(api->GetCommModemStatus(h,&status) && status == MS_CTS_ON);
    t = {0,0,1000,0,1000};
    CHECK(api->SetCommTimeouts(h,&t));
    const BYTE address[]{0xe0,0xff,3,0xf0,0xd9,0xcb,0xe0,0xff,3,0xf1,1,0xf4};
    CHECK(api->WriteFile(h,address,sizeof(address),&n,nullptr) && n == sizeof(address));
    const BYTE accepted[]{0xe0,0,3,1,1,5};
    CHECK(api->ReadFile(h,data,sizeof(accepted),&n,nullptr) && n == sizeof(accepted));
    CHECK(!std::memcmp(data,accepted,n));
    CHECK(api->GetCommModemStatus(h,&status) && status == (MS_CTS_ON|MS_DSR_ON));
    const BYTE request[]{0xe0,1,2,0x11,0x14};
    const BYTE reply[]{0xe0,0,4,1,1,0x31,0x37};
    COMSTAT queue{};
    DWORD errors = 0;
    for (int i = 0; i < 101; ++i) {
        CHECK(api->WriteFile(h,request,sizeof(request),&n,nullptr) && n == sizeof(request));
        if (!i) {
            const auto until = GetTickCount64() + 1000;
            do {
                CHECK(api->ClearCommError(h,&errors,&queue) && !errors);
                if (queue.cbInQue == sizeof(reply)) break;
                Sleep(1);
            } while (GetTickCount64() < until);
            CHECK(queue.cbInQue == sizeof(reply));
            CHECK(api->PurgeComm(h,PURGE_RXCLEAR|PURGE_TXCLEAR|PURGE_RXABORT|PURGE_TXABORT));
            CHECK(api->ClearCommError(h,&errors,&queue) && !queue.cbInQue);
            continue;
        }
        CHECK(api->ReadFile(h,data,sizeof(reply),&n,nullptr) && n == sizeof(reply));
        CHECK(!std::memcmp(data,reply,n));
    }
    CHECK(api->CloseHandle(h));
    CHECK(!api->GetCommState(h,&d) && GetLastError() == ERROR_INVALID_HANDLE);
    std::printf("Win32 %s OK: COM3, purge, 100 replies, close\n",wide ? "W" : "A");
    return 0;
}

int wmain(int argc, wchar_t** argv) {
    CHECK((argc == 2 || argc == 3) && std::wcslen(argv[1]) == 32);
    const auto suffix = argv[1];
    if (argc == 3) return winTest(suffix, !std::wcscmp(argv[2],L"--wide"));
    CHECK(stalledReader(suffix) == 0);
    HANDLE port = OpenJvsPort(L"COM3", suffix, TRUE);
    CHECK(port != INVALID_HANDLE_VALUE);
    JvsSerial serial{};
    CHECK(InitJvsSerial(port, &serial, sizeof(serial)));
    DCB line{};
    CHECK(GetJvsState(&serial, &line));
    line.BaudRate = CBR_115200;
    CHECK(SetJvsState(&serial, &line));
    CHECK(SetupJvsQueues(&serial, 4096, 4096));
    CHECK(SetJvsMask(&serial, EV_RXCHAR | EV_DSR));
    COMMTIMEOUTS deadlines{0,0,1500,0,1500};
    CHECK(SetJvsTimeouts(&serial, &deadlines));
    CHECK(DiscardJvsInput(port));
    DWORD status = 0;
    CHECK(GetJvsStatus(suffix, &status) && status == MS_CTS_ON);
    const BYTE address[]{0xe0,0xff,3,0xf0,0xd9,0xcb,0xe0,0xff,3,0xf1,1,0xf4};
    const BYTE accepted[]{0xe0,0,3,1,1,5};
    CHECK(exchange(serial, address, accepted));
    CHECK(GetJvsStatus(suffix, &status) && status == (MS_CTS_ON | MS_DSR_ON));
    const BYTE poll[]{0xe0,1,0x0d,0x20,1,3,0x21,2,0x22,6,0x32,3,0,0,0,0xb2};
    const BYTE neutral[]{0xe0,0,0x1a,1,1,0,0,0,0,1,0,0,0,0,1,128,0,128,0,128,0,128,0,128,0,128,0,1,0x1f};
    for (int i = 0; i < 100; ++i) CHECK(exchange(serial, poll, neutral));
    const BYTE reset[]{0xe0,0xff,3,0xf0,0xd9,0xcb,0xe0,1,2,0x11,0x14};
    const BYTE version[]{0xe0,0,4,1,1,0x31,0x37};
    CHECK(exchange(serial, reset, version));
    CHECK(GetJvsStatus(suffix, &status) && status == MS_CTS_ON);
    COMSTAT queue{};
    CHECK(GetJvsCommStatus(&serial, nullptr, &queue) && !queue.cbInQue);
    CHECK(CloseHandle(port));
    std::puts("C++ OK: COM3, address, 100 polls, reset, close");
    return 0;
}

