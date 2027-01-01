<p align="center">
  <img src="assets/icon.png" width="84" height="84" alt="Proxifier Switch icon">
</p>

<h1 align="center">Proxifier Switch</h1>

<p align="center">
  Stop Proxifier and its driver before playing Apex Legends. Start both again after the game.
</p>

<p align="center">
  <strong>C#</strong> · Windows Forms · .NET Framework 4.8 · Windows Batch
</p>

<p align="center">
  <a href="https://github.com/Jhnvlglmlbrt/proxifier-switch/releases/download/v1.2.1/ProxifierSwitch.exe"><strong>Download v1.2.1 for Windows x64</strong></a>
  · <a href="https://github.com/Jhnvlglmlbrt/proxifier-switch/releases/tag/v1.2.1">Release notes</a>
  · <a href="https://github.com/Jhnvlglmlbrt/proxifier-switch/releases/download/v1.2.1/SHA256SUMS.txt">SHA-256</a>
  · <a href="#build-and-test">Build from source</a>
</p>

## Why I built it

Apex Legends refused to launch on my PC while Proxifier was running. Closing the window could leave Proxifier in the system tray. Even after I exited the app, its driver could still be active.

I built Switch so I could turn both off before a game without uninstalling Proxifier or typing commands every time. It keeps my profiles and driver startup settings intact. I decide when to switch them back on.

## Quick start

You need 64-bit Windows, .NET Framework 4.8 and administrator access. Switch targets **Proxifier Standard Edition 4.14** with its driver installed. It looks for the app at `%ProgramFiles(x86)%\Proxifier\Proxifier.exe`. The portable edition is unsupported.

> [!WARNING]
> Applications may connect directly while Proxifier is off. Pause any applications that must always use the proxy before pressing Stop.

1. Download `ProxifierSwitch.exe` and open it. Windows asks for administrator rights to control the driver.
2. Before launching Apex, press **Остановить** (Stop). Wait for **Драйвер остановлен** (driver stopped) and **Proxifier закрыт** (app closed).
3. After closing Apex, press **Запустить** (Start). Wait for **Драйвер работает** (driver running) and **Proxifier открыт** (app open).

| Proxifier and driver running | Proxifier closed and driver stopped |
| :---: | :---: |
| ![Running state with Stop enabled](assets/running.png) | ![Stopped state with Start enabled](assets/stopped.png) |

*The examples use simulated states. The Russian interface refreshes every two seconds while idle.*

Switch checks the local process and driver status. It does not test the proxy connection, launch Apex, or modify the game or its anti-cheat software.

## Languages and technologies

| Language | What it does | Source |
| --- | --- | --- |
| **C#** | Implements the Windows Forms interface, driver control, process checks and automated tests. | [Application](src/) · [Tests](tests/) |
| **Windows Batch** | Runs the 64-bit C# compiler, embeds the icon and manifest, and runs the test suite. | [build.cmd](build.cmd) · [test.cmd](test.cmd) |

The [XML manifest](src/app.manifest) requests administrator rights and declares DPI awareness. PowerShell is used below to run commands and verify the download.

### How switching works

- **Stop** — [ProxifierExit.cs](src/ProxifierExit.cs) uses Win32 APIs through P/Invoke to find the Proxifier window and send its **File → Exit** command, even when the window is hidden in the tray. [ProxifierApp.cs](src/ProxifierApp.cs) checks the executable path and Windows session, then waits for the process to exit before Switch stops the driver.
- **Start** — [Switch.cs](src/Switch.cs) uses the .NET `ServiceController` class to start `ProxifierDrv`. Once Windows reports that the driver is running, Switch opens Proxifier if needed.

## Troubleshooting

| Symptom | What to do |
| --- | --- |
| Proxifier is waiting for input | Answer the dialog in Proxifier, then press Stop again. |
| Proxifier won't exit | Save pending changes first. Switch asks before forcing the process to close. Choose **Нет** (No) to cancel. |
| The driver is running but Proxifier is closed | Press Start to reopen the app. Check the installation path if it fails. |
| Switch reports another copy or session | Close the other instance manually. Switch refuses to stop a different copy. |
| Apex still won't launch | Check the exact error shown by the game. This utility only addresses the Proxifier conflict. |

## Verify the download

Run this in PowerShell from the download folder. Compare the result with [SHA256SUMS.txt](https://github.com/Jhnvlglmlbrt/proxifier-switch/releases/download/v1.2.1/SHA256SUMS.txt) for the published EXE.

```powershell
Get-FileHash .\ProxifierSwitch.exe -Algorithm SHA256
```

## Build and test

Clone the repository or extract its ZIP archive. From the project root, run the following in PowerShell.

```powershell
.\build.cmd --no-pause
.\test.cmd --no-pause
```

**Build** uses the 64-bit .NET Framework compiler (`csc.exe`) and writes `dist\ProxifierSwitch.exe`. It requires no package restore or Proxifier installation.

**Tests** run 23 checks against a separate test process and a simulated driver. They cover exit from the tray, restart order, timeout handling and protection against closing the wrong process. The suite reads the Exit menu resource from the installed Proxifier 4.14 executable. It never launches Proxifier or Apex and never changes the live driver.
