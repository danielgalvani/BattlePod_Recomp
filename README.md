# BattlePod

**English** · [Português (Brasil)](README.pt-BR.md)

BattlePod runs the Star Wars Battle Pod arcade game on Windows without TeknoParrot. **You’ll need your own copy of the game.** This repository contains the project’s original code and the `GameDll` folder, which is derived from OpenParrot. BattlePod is licensed under the [GPL-3.0](LICENSE).

## Gameplay and original arcade cabinets

<p align="center">
  <a href="Docs/Imagens/combate-espacial.jpg"><img src="Docs/Imagens/combate-espacial.jpg" width="49%" alt="Cockpit view of a space battle above a planet"></a>
  <a href="Docs/Imagens/combate-sobre-a-agua.jpg"><img src="Docs/Imagens/combate-sobre-a-agua.jpg" width="49%" alt="Starfighters battling over water between mountains"></a>
</p>

<p align="center">
  <a href="Docs/Imagens/arcade-original.jpeg"><img src="Docs/Imagens/arcade-original.jpeg" width="65%" alt="Two original Star Wars Battle Pod arcade cabinets side by side, with seats and controls"></a>
  <br>
  <em>Original Star Wars Battle Pod arcade cabinets.</em>
</p>

## Required game version

**Star Wars Battle Pod 1.00 (2014), Namco ES3** is the only version tested. It includes the five original stages.

- The installer recognizes version 1.00. For other versions, it displays a compatibility warning and lets you proceed.
- The Japanese version 1.10, “The Force Awakens” (Namco ES3X), **does not work**: it opens but stops at the cabinet’s USB dongle check.
- The Japanese version has [feature limitations](#features).

The game is not included. Supply your own copy as a `.zip` archive or an extracted game folder.

## Features

- **Built-in installer.** If the game is missing from the folder, `BattlePod.exe` prompts you to select the game archive or folder, copies the files, and opens the menu.
- **Start menu.** Use a keyboard, controller, or mouse to navigate General, Game, Controls, and Graphics. BattlePod remembers your settings between sessions.
- **Languages.** Choose English (default), Spanish, Russian, Indonesian, Thai, or Portuguese. This changes the menus, pause screen, and in-game text where translations are available. With Portuguese selected, the menus and pause screen appear in Portuguese and the game stays in English.
- **Difficulty.** Five settings, from “No death” to “Very hard,” determine how much damage your ship can take.
- **Volume.** Adjust gameplay and demo volume separately.
- **Free Play.** Enabled by default. When disabled, press Back on the controller or 5 on the keyboard to insert a coin. You can remap the controller button.
- **In-game menu (L3).** Disabled by default because opening it by accident restarts the game. [How it works](#in-game-menu-l3).
- **Graphics card.** Choose which GPU to use.
- **Resolution.** Choose from 1280×720 to 3840×2160, depending on your display.
- **Ultrawide (experimental).** Choose the 21:9 or 32:9 aspect ratio to show more of the scene on both sides instead of stretching or cropping it.
- **Display mode.** Choose windowed, borderless full screen (default), or exclusive full screen.
- **Pause.** Press Esc to pause video and audio, then choose Continue or Quit. The game stays paused if you switch apps. The original arcade game has no pause feature.
- **XInput controller support.** Use an Xbox controller or another XInput-compatible controller. Remap buttons and invert vertical aiming or throttle in the menu.
- **Camera privacy.** BattlePod [blocks camera access by default](#camera-privacy).

The Japanese version does not support pausing, resolution selection, camera blocking, or changes to the in-game language, difficulty, volume, and Free Play settings.

## BattlePod.ini settings

BattlePod saves menu settings in `BattlePod.ini` next to `BattlePod.exe`. It no longer uses `teknoparrot.ini`. The following optional settings are available only in the file.

| Setting | Effect |
|---|---|
| `Camera=on` | Allows the game to access your camera |
| `ExitKey=0x1B` | Sets the pause key using a hexadecimal Windows virtual-key code (0x1B is Esc) |

## Controls

| Action | Default input | Remapping options |
|---|---|---|
| Aim and steer | Left stick | Invert vertical axis only |
| Accelerate and brake | Right stick up/down | Invert axis only |
| Fire | RT | Remappable |
| Secondary weapon | A | Remappable |
| Change view | D-pad left | Remappable |
| Start | Start | Remappable |
| Insert coin when Free Play is off | Back or keyboard 5 | Controller button only |
| Pause | Esc on the keyboard | Only in `BattlePod.ini` |
| In-game menu (hold to open, service, navigation, confirm) | L3, R3, D-pad up/down, X | Fixed; L3 works only when the option is enabled under Game |

Assigning an in-game menu button to another action disables its original function. Gameplay requires a controller or a [joystick](#hotas-and-joysticks-experimental).

## In-game menu (L3)

The original arcade game has an operator menu for changing cabinet settings. To open it:

1. In the BattlePod start menu, open **Game** and turn on **IN-GAME MENU (L3)**. It is off by default.
2. Start the game, then press and hold L3 (click the left stick).
3. Use D-pad up/down to move and X to confirm.

Before you use it:

- **It interrupts your game.** Opening this menu restarts the game and can take it out of borderless full screen. Turn the option off again when you are done to avoid opening it by accident.
- **L3 cannot be remapped yet.** The other buttons used in this menu are also fixed.
- **Keep L3 free.** If you assign L3 to another action under **Controls**, the in-game menu will not open, even when the option is on. The same applies to D-pad up/down and X: if you assign them to another action, they stop working in this menu.
- **The BattlePod menu takes priority.** Set difficulty, volume, language, and Free Play there; those choices override the ones in the in-game menu.

## HOTAS and joysticks (experimental)

BattlePod can read a flight stick and throttle, including models with two separate USB devices. This support **has only been tested with simulated devices, not with a real HOTAS**. Xbox controllers remain the default and work as before.

1. Connect the HOTAS and open the BattlePod start menu.
2. Open **Controls** and change **CONTROLLER TYPE** from Xbox to HOTAS. The option shows “none found” if no device is detected.
3. Select each action and follow the prompt: move the stick or throttle in the requested direction and hold it, or press a button.
4. Start the game.

- **Automatic** uses BattlePod's best guess for your device. If something is wrong, set that line yourself.
- To reverse an axis, set it again and move it the opposite way from what the prompt asks.
- The middle of the throttle is neutral: push forward to accelerate, pull back to brake.
- If you choose a button or axis that another line uses, the two lines swap.
- The menus, pause screen, and in-game menu (L3) still need a keyboard, mouse, or Xbox controller. An Xbox controller also takes over any axis the HOTAS doesn't provide.
- `HotasDeadzone=3` in `BattlePod.ini` sets the neutral area in the center, from 0 to 50 percent.

If it doesn't work, the newest `launcher.log` in `BattlePodStandalone\App\logs` lists the detected devices and every axis and button used, on lines that start with `HOTAS:`. Include it when you report a problem.

## Camera privacy

The original arcade game activates the camera at startup without warning. The arcade cabinet uses it for features such as player photos. **BattlePod blocks camera access by default** on the supported game version.

To enable the camera, close the game and edit `BattlePod.ini` next to `BattlePod.exe`. Set the following option in the file.

    Camera=on

To disable it again, use `Camera=off`. If the file or setting is missing, start the game once from the menu.

## Install from a release

1. Extract the release archive to a folder outside Program Files on a drive with about 5 GB of free space.
2. Run `BattlePod.exe` and select your game archive or extracted folder. The installer leaves the original files untouched.
3. Once installation finishes, the installer tells you that you can delete the source copy if you wish. The start menu then opens.

BattlePod requires 64-bit Windows 10 or 11. Linux and SteamOS (Proton) have not been tested. The release includes .NET. The game also requires Microsoft Visual C++ 2010 SP1 (x64) and DirectX End-User Runtimes (June 2010). The installer warns you if either is missing. Check the [required game version](#required-game-version) before installing. If the installer fails, see [Manual installation](#manual-installation).

## Manual installation

If the built-in installer fails, you can copy the game files yourself. You need about 4 GB of free space.

1. Extract the release archive to a folder outside Program Files. The `BattlePod` folder becomes your game folder.
2. Extract your copy of game version 1.00 somewhere else, then open the folder that contains `Launcher`, `Binaries`, `Engine`, and `SWArcGame`.
3. Copy everything in it into the `BattlePod` folder, except the `.ps1` files (`init.ps1` and `project.ps1`). **Never run those files:** `init.ps1` changes your firewall, disks, and BitLocker settings.
4. Check that the game folders are next to `BattlePod.exe`:

       BattlePod\
         BattlePod.exe
         BattlePodStandalone\
         Binaries\
         Engine\
         Launcher\
         SWArcGame\
         ...

5. Install Microsoft Visual C++ 2010 SP1 (x64) and DirectX End-User Runtimes (June 2010) if you don't have them. BattlePod does not warn you about missing components when you install manually.
6. Run `BattlePod.exe`. It should open the start menu. If the install screen appears instead, the game folders are not next to `BattlePod.exe`.

## Repository layout

| Folder | Contents |
|---|---|
| `App` | C# source for `BattlePod.exe`, including the start menu, settings, JVS server, game startup, controller input, pause, and exit. Windows stores the GPU choice in its graphics preferences. |
| `BattlePodIO` | C++ source for `BattlePodIO.dll`, which provides the virtual COM3 port used by the server and game |
| `GameDll` | C++ source for `BattlePodGame.dll`, loaded by the launcher and game. Derived from OpenParrot. See [GameDll/NOTICE.md](GameDll/NOTICE.md) for changes. |
| `Tests` | JVS and serial communication tests that run without launching the game |
| `Ferramentas` | Tools for monitoring disk access with Process Monitor, available separately |
| `Docs` | Project notes and BattlePodIO documentation |
| `Historico` | Original JVS server, build scripts, and launchers from earlier development stages |

## Build and install

You’ll need the .NET 8 SDK and Visual Studio 2022 Build Tools with x64 C++ support.

    powershell -ExecutionPolicy Bypass -File Compilar.ps1
    powershell -ExecutionPolicy Bypass -File Instalar.ps1
    powershell -ExecutionPolicy Bypass -File Publicar.ps1

- `Compilar.ps1` builds the project in `bin` and runs the tests without touching the game.
- `Instalar.ps1` builds and tests the project before replacing `BattlePod.exe` and `BattlePodGame.dll` in the game folder. It backs up the previous files in `bin\anterior`. Add `-BattlePodIO` to install `BattlePodIO.dll` as well.
- `Publicar.ps1` creates the release folder at `bin\release\BattlePod` and places `BattlePod-<version>.zip` alongside it. Use `-Destino` to create only the folder at the specified location. The first run downloads the bundled .NET packages from nuget.org. The version shown in the menu comes from `App\App.csproj`.

This repository is the primary source tree. The copies in `Star Wars Battle Pod\BattlePodStandalone` are historical. Edit [Docs/RECOMP_NOTES.md](Docs/RECOMP_NOTES.md) here. `Instalar.ps1` copies the notes to the game folder.

The scripts in `Historico` depend on the original folder layout and cannot run from this location.

## What’s excluded

- The game, the manufacturer’s launcher, and the manufacturer’s scripts.
- Binaries, logs, build output, and reference copies.

`Instalar.ps1` expects the development layout, with the game folder next to this repository and a `BattlePodStandalone` folder inside the game folder. For a fresh installation, use the release package.

## Credits and third-party licenses

### SDL (zlib)

[SDL 3](https://github.com/libsdl-org/SDL), by Sam Lantinga and contributors, reads HOTAS devices and joysticks. `SDL3.dll` is the unmodified official file, downloaded from GitHub by `Compilar.ps1`.

This project builds on the work of the TeknoParrot and OpenParrot teams.

### OpenParrot (GPL-3.0)

[teknogods/OpenParrot](https://github.com/teknogods/OpenParrot) by NTA, avail, Reaver, and contributors. BattlePodGame.dll is a smaller, modified version based on commit `fc8ba63`. It uses the following components.

- `StarWars.cpp` provides Star Wars Battle Pod support, including HASP dongle emulation and launcher adjustments.
- `ES3XLauncherHook.cpp` loads the DLL into the game and was modified to reduce startup time.
- `amJvs.cpp` handles the JVS port and was adapted to use BattlePodIO.
- `WindowedDx9.cpp` and `WindowedDxgi.cpp` provide windowed mode.
- Other components include `DirectInputWrapper.cpp`, `FpsLimiter.cpp`, and utilities (`PE`, `InitFunction`, `Utils`, `GameDetect`, and `win64init.asm`).
- `Main.cpp` implements the rewritten entry point and game detection, based on `dllmain.cpp`, `GameDetect.cpp`, and `Global.cpp`.

Earlier versions also used the full OpenParrotLoader and OpenParrot64.dll. The entry-point DLL loading code in `App\GameProcess.cs` is an independent implementation of the technique used by the loader.

### TeknoParrotUI (GPL-3.0)

The project consulted the [mightymikem/TeknoParrotUI fork](https://github.com/mightymikem/TeknoParrotUI). The JVS server in `App\JvsServer.cs` and `Historico\JvsStandalone\Program.cs` uses `SerialPortHandler.cs`, `JvsHelper.cs`, `JvsPackageEmulator.cs`, and `amJvsPipe.cs` as references. For compatibility, the server keeps the names `TeknoParrot_JVS` and `TeknoParrot_JvsState` and the same JVS board identifier. A line-by-line comparison found no copied sections beyond standard .NET and Windows boilerplate.

### Other BattlePodGame.dll components

| Component | Author | License |
|---|---|---|
| [MinHook](https://github.com/TsudaKageyu/minhook) | Tsuda Kageyu | BSD 2-Clause |
| Hacker Disassembler Engine | Vyacheslav Patkov | BSD 2-Clause, included with the MinHook license |
| injector | LINK/2012 (Denilson das Mercês Amorim) | Permissive license at the top of each file |
| Frame limiter, via OpenParrot | [ThirteenAG/d3d9-wrapper](https://github.com/ThirteenAG/d3d9-wrapper) | Unlicense |

### Project license

This repository is distributed under the [GPL-3.0](LICENSE). Third-party components retain their original notices and licenses in `GameDll\LICENSE`, `GameDll\deps\MinHook-LICENSE.txt`, and the headers of individual files. Anyone distributing the binaries must also offer the corresponding source code.

## Legal notices

- BattlePod is an unofficial, noncommercial fan project focused on preservation and interoperability. It has no affiliation with, sponsorship from, or endorsement by the companies or projects mentioned here.
- **Star Wars** and all related names, characters, and other elements are trademarks and/or copyrighted works of Lucasfilm Ltd., a subsidiary of The Walt Disney Company.
- **Star Wars Battle Pod** is an arcade game developed and published under license by Bandai Namco. Bandai Namco and Namco are trademarks of their respective owners.
- Unreal Engine is a trademark of Epic Games. Windows, DirectX, Xbox, and .NET are trademarks of Microsoft. All other trademarks belong to their respective owners.
- The logo used in the icon and menu, the screenshots, and the photograph of the arcade cabinets belong to their respective owners and are outside the scope of the project license.
- This repository includes no game files, keys, data, or instructions on where to obtain them. Use BattlePod only with a copy you have the right to use.
- The software is provided as is, without warranty of any kind.
