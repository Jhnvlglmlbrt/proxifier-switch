<p align="center">
  <img src="assets/icon.png" width="88" height="88" alt="Proxifier Switch icon">
</p>

<h1 align="center">Proxifier Switch</h1>

<p align="center">
  Stop Proxifier and its Windows driver before playing Apex Legends. Start both again after the game.
</p>

<p align="center">
  <a href="https://github.com/Jhnvlglmlbrt/proxifier-switch/raw/refs/heads/main/dist/ProxifierSwitch.exe"><strong>Download Proxifier Switch 1.2.1 for Windows x64</strong></a>
  · <a href="dist/SHA256SUMS.txt">SHA-256</a>
</p>

## Why I built it

Apex Legends refused to launch on my PC while Proxifier was running. Closing the window could leave Proxifier in the system tray, and even after I exited the app, its driver could still be active.

I wanted to play without uninstalling Proxifier or running commands as administrator every time. Switch lets me stop both components before I play and bring them back afterward. It leaves my profiles and driver startup settings alone.

## How to use it

Download `ProxifierSwitch.exe` and open it. Windows asks for administrator rights to control the driver. The interface is in Russian and refreshes every two seconds.

| When | Button | What happens |
| --- | --- | --- |
| Before launching Apex | **Остановить** · Stop | Switch asks Proxifier to exit, waits for the process to finish, then stops `ProxifierDrv`. |
| After closing Apex | **Запустить** · Start | Switch starts the driver, waits for Windows to report that it is running, then opens Proxifier. |

Wait for **Драйвер остановлен** (driver stopped) and **Proxifier закрыт** (app closed) before starting the game.

> [!WARNING]
> While Proxifier is off, applications may connect directly. Close or pause anything that must always use the proxy before pressing Stop.

If Proxifier is waiting for input, respond to its dialog and try again. If it stops responding, Switch asks before forcing it to close. Save pending changes first.

Switch only controls Proxifier and its driver. It leaves Apex Legends and its anti-cheat software untouched. Other launch errors may have different causes.

## Requirements

- Windows x64 with .NET Framework 4.8 and administrator access.
- Proxifier Standard Edition for Windows. This version targets 4.14 installed at `C:\Program Files (x86)\Proxifier\Proxifier.exe`.
- Proxifier and its driver must already be installed. The portable edition uses a different setup.

## Build and test

Clone the repository or extract its ZIP archive. From the project directory, run the following in PowerShell.

```powershell
.\build.cmd --no-pause
.\test.cmd --no-pause
```

The build uses the 64-bit .NET Framework C# compiler and writes `dist\ProxifierSwitch.exe`. No package restore is needed.

The 23 checks use a separate test process and a simulated driver. They cover exit from the tray, restart order, confirmation on timeout, and protection against closing the wrong process. The tests read the Exit menu resource from the installed Proxifier 4.14 executable without running it. They do not switch the live driver or launch Apex.
