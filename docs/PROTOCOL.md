# HyperX DuoCast USB protocol

What DuoCast Colors sends to the mic, written from observing NGENUITY 5.38 and testing on a DuoCast.
The mic has an internal USB hub with two devices:

| USB ID | Part | Used for |
|---|---|---|
| `03F0:0A8C` | audio device, HID interface 3, collection 2 | gain, mute, monitoring, low-cut, polar pattern |
| `03F0:098C` | lighting controller, HID interface 0 | brightness, colors, stored effect |

DuoCast Colors only uses the lighting controller.

## Lighting controller: feature reports

All reports are 65 bytes, report ID 0 (`buf[0] = 0`). Commands use `buf[1] = 0x04`, `buf[2] = command`,
with parameters from `buf[9]`. After most commands, read the feature report back:
success means `reply[2] == command` and `reply[4] == 1`.

| Cmd | Meaning |
|---|---|
| `0x58` | Get lights info. Reply: `[9]` brightness 0–255, `[16]` reverse flag |
| `0x57` | Set lights info: send `04 57` with `[9]=1`, verify, then a report with `[13]` brightness 0–255 and `[17]` reverse flag (other bytes 0) |
| `0xF2` | Live frame: send `04 F2` with `[9]=1`, then a report of 14 entries `81 R G B` starting at `buf[1]` (entry 0 = LED 1, entry 1 = LED 2) |
| `0x53` | Start effect upload |
| `0x02` | End of transaction |
| `0x23` | Commit uploaded effect, `[9]=1` |
| `0xFD` | Restore factory lighting, `[9]=0` |

The mic has **2 LEDs**.

### Live frames

A single `0xF2` frame shows for an instant only: the mic returns to its stored effect unless frames keep
arriving. Streamed at ~25 fps they hold. This is what NGENUITY does while it runs.

### Storing an effect

An effect is a list of frames at 25 fps (40 ms each), at most 720 frames (28.8 s). Each frame is 8 bytes:
`81 R1 G1 B1 81 R2 G2 B2`.

1. `04 53`, with `[9..10]` = number of 64-byte data chunks (little-endian). Verify.
2. The data, 64 bytes per report starting at `buf[1]`, 10 ms apart.
3. `04 02`. Verify.
4. `04 23` with `[9]=1`. Verify.
5. Trailer: `[1]=0x08`, `[60]` = ms per frame, `[61..62]` = frame count (little-endian), `[63]=0xAA`, `[64]=0x55`.
6. `04 02`. Verify, then wait about 1 s.

The stored effect plays by itself on power-up, with no software, until replaced.

## QuadCast S (untested)

DuoCast Colors also opens the lighting controller of the QuadCast S, on interface 0 of any of these USB IDs:
`0951:171F`, `03F0:0F8B`, `03F0:028C`, `03F0:048C`, `03F0:068C`.

The IDs come from the [QuadcastRGB](https://github.com/Ors1mer/QuadcastRGB) project, which drives the
QuadCast S and the DuoCast with the same live frames: `04 F2` with `[9]=1`, then `81 R G B` for the upper
zone and `81 R G B` for the lower zone. Everything else on this page (brightness, storing an effect,
factory reset) has only been tested on a DuoCast and is assumed, not confirmed, to work on a QuadCast S.

The QuadCast 2 S (`03F0:02B5`) uses a different protocol and is not supported.

## Audio device: output reports (reference)

Not used by DuoCast Colors. 65-byte output reports with `buf[0] = 0x66`, `buf[1]` = command, `buf[2]` = value.

| Cmd | Meaning |
|---|---|
| `0x05` / `0x85` | Set / get polar pattern (1 cardioid, 2 omni) |
| `0x06` / `0x86` | Set / get mute (1 muted) |
| `0x07` / `0x87` | Set / get low-cut filter (1 on) |
| `0x08` / `0x88` | Set / get gain (raw 37–93 in steps of 2) |
| `0x09` / `0x89` | Set / get monitoring, i.e. sidetone (1 = monitoring **off**) |

Replies arrive as input reports with the same `0x66` header and the command echoed in `buf[1]`.
A tap on the mic's mute button sends `0x06`. These settings are kept by the mic across replugs.
