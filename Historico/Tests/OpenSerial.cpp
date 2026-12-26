// Test the original serial entry points without installing any system hooks.
#define BATTLEPOD_IO
#define BATTLEPOD_SERIAL_TEST
#include <Functions/Ring_amLib/amJvs.cpp>
#include <cstdio>

GameID GameDetect::currentGame = GameID::StarWarsEs3X;
bool GameDetect::IsTypeX() { return false; }
void mt6SerialTouchInit() { std::abort(); }

#define REQUIRE(expr) do { if (!(expr)) { std::fprintf(stderr,"Serial line %d: %s (%lu)\n",__LINE__,#expr,GetLastError()); return 1; } } while (false)

int wmain(int argc, wchar_t** argv) {
    REQUIRE(argc == 3 && wcslen(argv[1]) == 32);
    bpChannel = argv[1];
    const bool launcher = !wcscmp(argv[2], L"--launcher");
    if (launcher) GameDetect::currentGame = GameID::StarWarsEs3XLauncher;
    hookPort = "COM3";
    constexpr DWORD rw = GENERIC_READ | GENERIC_WRITE;
    HANDLE h = launcher ?
        Hook_CreateFileW(L"COM3",rw,0,nullptr,OPEN_EXISTING,0,nullptr) :
        Hook_CreateFileA("COM3",rw,0,nullptr,OPEN_EXISTING,0,nullptr);
    REQUIRE(h != INVALID_HANDLE_VALUE && bpOwns(h));
    DCB line{};
    REQUIRE(Hook_GetCommState(h,&line) && line.ByteSize == 8);
    line.BaudRate = CBR_115200;
    REQUIRE(Hook_SetCommState(h,&line));
    COMMTIMEOUTS t{0,0,500,0,500}, actual{};
    REQUIRE(Hook_SetCommTimeouts(h,&t));
    REQUIRE(Hook_GetCommTimeouts(h,&actual) && actual.ReadTotalTimeoutConstant == 500);
    DWORD n = 0, status = 0;
    REQUIRE(Hook_GetCommModemStatus(h,&status) && status == MS_CTS_ON);
    const BYTE address[]{0xe0,0xff,3,0xf0,0xd9,0xcb,0xe0,0xff,3,0xf1,1,0xf4};
    REQUIRE(WriteFile(h,address,sizeof(address),&n,nullptr) && n == sizeof(address));
    BYTE data[32]{};
    REQUIRE(ReadFile(h,data,6,&n,nullptr) && n == 6 && !memcmp(data,"\xe0\0\3\1\1\5",6));
    REQUIRE(Hook_GetCommModemStatus(h,&status) && status == (MS_CTS_ON | MS_DSR_ON));
    const BYTE poll[]{0xe0,1,0x0d,0x20,1,3,0x21,2,0x22,6,0x32,3,0,0,0,0xb2};
    const BYTE neutral[]{0xe0,0,0x1a,1,1,0,0,0,0,1,0,0,0,0,1,128,0,128,0,128,0,128,0,128,0,128,0,1,0x1f};
    DWORD errors = 0;
    COMSTAT q{};
    for (int i = 0; i <= 100; ++i) {
        REQUIRE(WriteFile(h,poll,sizeof(poll),&n,nullptr) && n == sizeof(poll));
        if (i == 0) {
            const auto end = GetTickCount64() + 1000;
            do {
                REQUIRE(Hook_ClearCommError(h,&errors,&q) && !errors);
                if (q.cbInQue == sizeof(neutral)) break;
                Sleep(1);
            } while (GetTickCount64() < end);
            REQUIRE(q.cbInQue == sizeof(neutral));
            REQUIRE(Hook_PurgeComm(h,PURGE_RXCLEAR | PURGE_RXABORT));
            REQUIRE(Hook_ClearCommError(h,&errors,&q) && !q.cbInQue);
            continue;
        }
        REQUIRE(ReadFile(h,data,sizeof(neutral),&n,nullptr) && n == sizeof(neutral));
        REQUIRE(!memcmp(data,neutral,sizeof(neutral)));
    }
    REQUIRE(CloseHandle(h));
    std::printf("amJvs %s OK: 100 polls\n",launcher ? "launcher" : "game");
    return 0;
}
