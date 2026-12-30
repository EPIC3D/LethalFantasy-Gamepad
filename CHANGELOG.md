# Changelog

## 0.1.2 - 2026-12-30 (game beta 1.0.3)
- The settings file is now `BepInEx/config/gamepad.cfg`. At the first start the mod renames the old
  `com.epicopy.lethalfantasygamepad.cfg`, so your settings are kept.
- The mod is called "Gamepad" in the game's MODS tab.
- Ready for the [LethalFantasy Mod Manager](https://github.com/EPIC3D/LethalFantasy-ModManager): the release is
  signed and says which game versions it was tested with (`game-versions.txt`).

## 0.1.1 - 2026-12-27 (game beta 1.0.3)
> **The new parts were not tested with a real controller.** Reports are welcome.

- New: the right stick also looks up and down on the flat screen (`LookSpeed`, `InvertLook`). In VR your head does that.
- New: works with Handle With Care 0.11.0 in the lobby. RT / R2 touches and strokes, LT / L2 is the second hand,
  R3 is its walk key (tap, double tap, hold), D-pad up listens at her tummy, A / Cross wriggles you free, and
  X / Square asks to be put down while you are in her hand. Its own key settings are used.
- Fixed: a distant giant footstep rumbled twice with RealityCheck's quake delay on. The rumble now comes only
  with the actual ground shake, and stays silent when another mod mutes the step.
- Fixed: the bag could not be closed from the pad (B / Circle opened the pause menu instead). Y / Triangle and
  B / Circle now close it.
- Fixed: a button still held when a menu closes no longer acts in play (B / Circle made you crouch).
- Fixed: DualShock 4 / DualSense touchpad did not work after replugging the controller, or when it was plugged in
  after the game started.
- Fixed: clicks and keys could go to another program when the game window was not in front.
- Fixed: the short full-power kick at the start of each rumble ignored the `Rumble` strength setting.

## 0.1.0 - 2026-12-19 (game beta 1.0.3)
First release.
- Gamepad input for every game action (keyboard and mouse keep working), analog movement, right stick
  turn (smooth or snap), menu control (stick moves the cursor, A/Cross clicks, B/Circle back).
- Prompts name the pad button too ("E / Square").
- DualShock 4 / DualSense touchpad as menu mouse (USB); touchpad click = select.
- Rumble on giant footsteps (height and distance based, felt in the lobby too), camera shakes, damage
  and knockbacks, tuned for ERM motors
  (spin-up kick, short pulses, no rattling tail).
- Tested: DualShock 4 (USB). Implemented but untested: Xbox / XInput pads, DualSense (USB rumble),
  Steam Controller / Steam Deck through Steam Input.
- Settings appear in the LF Mod Menu MODS tab. LethalFantasy VR shows a button help line on its menu panel.
