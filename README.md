<p align="center">
  <img src="assets/icon-256.png" width="96" alt="">
</p>

<h1 align="center">DuoCast Colors</h1>

<p align="center">
  Set the lighting of your <b>HyperX DuoCast</b> once, save it in the mic, and stop running NGENUITY.<br>
  No background process, no handle leak, no account.
</p>

<p align="center">
  <a href="../../releases/latest"><b>Download</b></a> ·
  <a href="docs/FINDINGS.md">Why NGENUITY leaks</a> ·
  <a href="docs/PROTOCOL.md">How it talks to the mic</a>
</p>

<p align="center">
  <img src="docs/screenshot.png" width="520" alt="DuoCast Colors window: animated mic preview, effect tiles, color, brightness and favorites">
</p>

---

## The problem

If you own a DuoCast, you probably leave HyperX NGENUITY running all the time, because the mic's lights
go dark or back to default as soon as NGENUITY closes.

But NGENUITY's background helper, `NGenuity2Helper.exe`, **leaks a process handle for every program on your
PC every 3 seconds**. After a day or two Windows runs out of memory: 99% memory used, disk at 100%, apps
failing to start. A reboot fixes it until it happens again. Check yours in PowerShell:

```powershell
(Get-Process NGenuity2Helper).HandleCount
```

A normal process holds a few thousand handles. If yours is in the hundreds of thousands or millions, you
have the leak. HyperX stopped supporting this version of NGENUITY in August 2025, so no fix is coming.

## Why the colors don't stay

While NGENUITY runs, it **streams** your lighting to the mic live, 25 times a second. It only writes the
effect into the mic's own memory when you use its separate "sync to device" step, which is easy to miss.
So the colors seem to work, but they vanish when NGENUITY closes, and the only way to keep them is to leave
the leaking helper running.

## The fix

DuoCast Colors writes your effect **into the mic's memory**. After that the mic shows it by itself: after a
replug, after a reboot, and on any PC, with no HyperX software installed or running.

1. [Download](../../releases/latest) one of the two files; both include everything they need:
   - `DuoCastColors-Setup-<version>.exe` installs for your user only (no administrator rights) and adds a
     Start menu shortcut and an uninstall entry.
   - `DuoCastColors-<version>-portable.zip` holds a single `DuoCastColors.exe` that runs from anywhere,
     with nothing to install.
2. Open **DuoCast Colors**, pick an effect and colors. The mic previews them live.
3. Click **Save to mic**, then close the window. Nothing keeps running.
4. Turn NGENUITY off at startup: **Settings → Apps → Startup → NGENUITY → Off**.
   The leak is gone, and your colors stay.

Open DuoCast Colors again whenever you want a new look.

Use at your own risk. The app writes to the mic's memory with the same commands NGENUITY uses, and a
**Factory reset** button restores the mic's original lighting.

### Effects

Solid · Two colors (one per LED) · Breathing · Blink · Color cycle · Rainbow wave, with speed and
brightness. Save favorite looks and switch between them with one click.

### What it does not do

- Gain, monitoring and the low-cut filter are stored in the mic too and are left untouched.
  Mute is the button on the mic.
- Noise cancellation in NGENUITY comes from a separate Realtek driver. This app does not touch it.
  Teams, Discord, Zoom and Windows' own Voice Clarity have their own noise suppression.
- Only the DuoCast and, experimentally, the QuadCast S. Other HyperX devices use different commands.

### QuadCast S (experimental)

The app also detects the HyperX QuadCast S, which has the same two light zones and takes the same live
colors as the DuoCast. **Saving into a QuadCast S is untested**: nobody has confirmed yet that it keeps the
look after a replug. If you have one, set a look, click **Save to mic**, unplug the mic and plug it back
in, and [open an issue](../../issues) to say whether the look stayed. The QuadCast 2 S uses a different
protocol and is not supported.

## Windows says "Windows protected your PC"

The files are not code-signed (signing certificates cost a yearly fee), so SmartScreen warns about them.
Click **More info → Run anyway**. To check that your download is the published one, compare its
SHA-256 hash with the one listed on the release page:

```powershell
Get-FileHash .\DuoCastColors-* -Algorithm SHA256
```

## Already running a leak workaround?

Tools like [ngenuity-handle-leak-fix](https://github.com/2xtidev/ngenuity-handle-leak-fix) clean up the
leaked handles while NGENUITY keeps running. With your colors saved in the mic you don't need NGENUITY
running at all, so you don't need the workaround either. If you keep NGENUITY for another device, keep using
that tool. [docs/FINDINGS.md](docs/FINDINGS.md) explains the root cause of both the leak and the
"100% CPU after sleep" problem.

## For developers

You don't need to build anything to use the app: the installer on the
[releases page](../../releases/latest) is ready to run. To build from source:

The only prerequisite is the [.NET 10 SDK](https://dotnet.microsoft.com/download)
(`winget install Microsoft.DotNet.SDK.10`).

**Build and run**

```powershell
dotnet build -c Release
.\bin\Release\net10.0-windows\DuoCastColors.exe
```

**Build the release files**

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

This writes `dist\DuoCastColors-<version>-portable.zip`: a single self-contained `DuoCastColors.exe` with
.NET inside, which runs from anywhere with nothing to install. If [Inno Setup 6](https://jrsoftware.org/isdl.php)
is installed, it also builds `dist\DuoCastColors-Setup-<version>.exe`; `-Installer` makes that mandatory and
offers to install Inno Setup for you (per user, no admin rights). Both files' SHA-256 are printed at the end.

If you downloaded the source as a ZIP, keep the `-ExecutionPolicy Bypass` part: Windows marks scripts
from the internet as blocked.

**Notes**

- .NET 10, Windows Forms, no package dependencies.
- `DuoCastColors.exe --apply` re-writes the last saved look into the mic and exits.
- The mic is driven through 65-byte HID feature reports on USB `03F0:098C`, interface 0.
  See [docs/PROTOCOL.md](docs/PROTOCOL.md), which also lists the QuadCast S IDs.
- Settings and favorites: `%LOCALAPPDATA%\DuoCastColors\settings.json`.

The protocol was learned by observing how NGENUITY talks to the mic, for interoperability. This repository
contains no HyperX or HP code.

## License

[MIT](LICENSE). HyperX and DuoCast are trademarks of HP Inc. This project is not affiliated with,
endorsed by, or sponsored by HP Inc. or HyperX.
