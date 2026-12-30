<p align="center">
  <img src="assets/gamepad_banner.svg" alt="LethalFantasy Gamepad" width="600">
</p>

<p align="center">
  <img src="https://img.shields.io/badge/dynamic/json?url=https%3A%2F%2Fraw.githubusercontent.com%2FEPIC3D%2FLethal-Fantasy-Projects%2Fmain%2Fdownloads.json&query=%24.repos.Gamepad.total&color=green&label=Total%20Downloads" alt="Total Downloads">
  <img src="https://img.shields.io/badge/dynamic/json?url=https%3A%2F%2Fraw.githubusercontent.com%2FEPIC3D%2FLethal-Fantasy-Projects%2Fmain%2Fdownloads.json&query=%24.repos.Gamepad.latest&color=blue&label=Latest%20Release" alt="Latest Release Downloads">
</p>

<br>

# Gamepad – controller support for LethalFantasy

A BepInEx 5 mod that adds gamepad support to LethalFantasy (the game has keyboard + mouse and a
one-handed mouse mode only). Works in the normal game and in VR with
[LethalFantasy VirtualReality](https://github.com/EPIC3D/LethalFantasy-VirtualReality).

Supports **LethalFantasy beta 1.0.3**.

**LethalFantasy** is made by **LadyAlice** – support the original game on
[Patreon](https://www.patreon.com/cw/LadyAliceR18). This is an unofficial
fan-made mod and is not affiliated with or endorsed by the game's creator.

> **Early release.** Tested **only with a DualShock 4 (PS4 controller) over USB**. Xbox / XInput
> pads, the DualSense (PS5) and the Steam Controller / Steam Deck are implemented but untested.
> Reports are welcome.

> **Disclaimer:** This software is provided "as is", without warranty of any
> kind. Use it at your own risk. The author accepts no responsibility for any
> damage, data loss or game issues resulting from its use. See
> [LICENSE](LICENSE) for details.

## What it does

- Every game action on the pad; keyboard and mouse keep working.
- Prompts name the pad button too ("E / Square").
- Menus: stick / D-pad moves the mouse cursor, A / Cross clicks, B / Circle goes back, right stick
  scrolls. On DualShock 4 / DualSense the touchpad moves the cursor and a touchpad click selects.
- Rumble on giant footsteps (by height and distance, also in the lobby), camera shakes, damage and
  knockbacks, tuned for rumble motors (quick kick, short pulses, no rattling tail).
- In VR (with LethalFantasy VirtualReality) the menu panel shows a button help line.

| Pad (Xbox / PlayStation) | In play | In menus |
|---|---|---|
| Left stick | move (analog) | cursor |
| Right stick | turn (smooth or snap), look up / down (not in VR) | scroll |
| A / Cross | jump | click |
| B / Circle | crouch | back, close the bag |
| X / Square | interact (E) | |
| Y / Triangle | inventory | close the bag |
| RT / R2 | use | |
| LT / L2 | throw | |
| LB, RB / L1, R1 | inventory left / right | |
| L3 | sprint while moving | |
| D-pad down, Back / Share | drop | cursor (D-pad) |
| Start / Options | pause | pause |
| Touchpad (PS) | | cursor, click |

### With Handle With Care

In the lobby, with [Handle With Care](https://github.com/EPIC3D/LethalFantasy-HandleWithCare) installed (0.11.0 or later for all of it):

| Pad (Xbox / PlayStation) | Does |
|---|---|
| RT / R2 | touch; hold and move the view to stroke (left mouse button) |
| LT / L2 | the second hand (right mouse button) |
| R3 | walk key: tap = come / go there, double tap = follow, hold = go home |
| D-pad up | listen at her tummy (`L`) |
| X / Square | take things, and in her hand: put me down |
| A / Cross, repeatedly | wriggle free from under her foot |
| Right stick up / down, left / right | nod for yes, shake for no (with `SnapTurn` = 0) |

The prompts on screen still name the keyboard key. Not tested with a real controller yet.

## Supported controllers

- **DualShock 4** (USB) – tested. Rumble and touchpad over USB only, not Bluetooth.
- **Xbox and XInput pads** – untested.
- **DualSense / DualSense Edge** (USB) – same layout as the DualShock 4, own rumble report; untested.
- **Steam Controller, Steam Deck, any pad under Steam Input** – Steam presents it as an XInput pad
  (start the game from Steam with Steam Input on); untested.

## Install

Unzip into the game folder ([BepInEx 5](https://github.com/BepInEx/BepInEx/releases) (x64, 5.4.x) required). The file goes to
`BepInEx/plugins/LethalFantasyGamepad/LFGamepad.dll`.

## Settings

In the game's MODS tab (LF Mod Menu) or `BepInEx/config/gamepad.cfg`
(up to 0.1.1: `com.epicopy.lethalfantasygamepad.cfg`; renamed at the first start):
`Enabled`, `Rumble` (strength, 0 = off), `Deadzone`, `TurnSpeed`, `LookSpeed` (0 = off), `InvertLook`, `SnapTurn` (degrees, 0 = smooth),
`CursorSpeed`, `TouchpadSpeed`. In VR set only one snap turn: this mod's `SnapTurn` or the VR mod's
`Comfort.SnapTurnDegrees`.

## Building

Copy `GamePath.props.example` to `GamePath.props` and set your game path, then `./pack.sh`
(builds, lays out `dist/` and the release zip).

## Notes

- This is an unofficial fan mod and is not affiliated with the LethalFantasy developers.
- No game content is included or redistributed.

## License

[MIT](LICENSE)

## Support

If you enjoy the game, please support its author, LadyAlice, first:
<https://www.patreon.com/cw/LadyAliceR18>.

If you'd also like to support this mod:

[![ko-fi](https://ko-fi.com/img/githubbutton_sm.svg)](https://ko-fi.com/E6Z42AUOBQ)
