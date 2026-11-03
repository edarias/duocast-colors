# Why NGENUITY's helper leaks (and spins at 100% CPU)

Analysed on NGENUITY 5.38.0.0 from the Microsoft Store, `NGenuity2Helper.exe` 2.38.0.0, Windows 11 26H2.
The helper is a .NET Framework 4.6.1 program. This page describes its behavior; it contains none of its code.

## The leak

The helper has a small routine that turns a process ID into the program's file path. It opens the process
with `OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION)`, reads the path with `QueryFullProcessImageName`,
and returns. **It never calls `CloseHandle`.** Nothing in the helper does: `CloseHandle` is declared but
never used.

A background thread runs for as long as the helper is alive. Every pass it:

- calls that routine for the foreground window's process (to switch game-linked lighting presets);
- calls `Process.GetProcesses()` and runs the routine on **every** process. In the default branch this
  only checks whether the NGENUITY 3 beta (`ngenuity3-srv-communication-hub`) is running. The game-preset
  and headset-game branches repeat the same full scan;
- sleeps 3 seconds.

So every 3 seconds it leaks one handle per process it is allowed to open.

**Prediction:** leak rate ≈ (processes a normal user can open with `PROCESS_QUERY_LIMITED_INFORMATION`) ÷ 3 s.

| Machine | Openable / running | Predicted | Measured |
|---|---|---|---|
| Dell Precision 7680, Windows 11 26H2 | 142 / 318 | 47.3 handles/s | 47.4 handles/s (30 s sample) |

This matches the observations in
[ngenuity-handle-leak-fix](https://github.com/2xtidev/ngenuity-handle-leak-fix): the rate follows the
number of running processes, it leaks whether NGENUITY is used or idle, and every target process is hit.
Handles to processes that have exited keep them alive as zombies. One DuoCast owner reported the mic's
light going out at about the time the helper would reach Windows' per-process limit of about 16.7 million
handles.

A one-line fix (closing the handle) would solve it, but the Store package is signed and can't be patched.

## The 100% CPU after sleep

At the top of the same loop, the helper gets the foreground window. If there is none, it goes straight to
the next pass **without sleeping**. There is no foreground window on the lock screen, on the secure desktop,
just after resume, or while a Remote Desktop session is disconnected. During that time the loop spins on one
core. It opens no handles while spinning, because it never reaches the leaking routine, and it recovers by
itself once a window gets focus again.

## Why people keep the helper running (DuoCast)

While NGENUITY runs, its effect engine streams the lighting to the mic live, about 25 frames per second.
It writes the effect into the mic's own memory only on an explicit "sync to device" command from the
NGENUITY window. When NGENUITY closes, the mic falls back to whatever it last stored. Many owners never find
the sync step, so the only way to keep their colors is to leave NGENUITY, and its leaking helper, running.

Saving the effect into the mic removes the need for any software. Verified: a saved effect survives a replug
and shows on a second PC with no HyperX software running.

## What the leaking loop is for

- Game-linked presets: switch the lighting preset when a linked game's window is in front.
- Headset game detection, for headset audio features.
- Detecting the NGENUITY 3 beta.

A DuoCast with a stored effect needs none of it.
