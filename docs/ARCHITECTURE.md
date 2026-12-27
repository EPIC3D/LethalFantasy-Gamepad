# Architecture

How the Gamepad mod reads your controller and passes it to the game.

| Colour in the diagrams | Meaning |
|---|---|
| 🟦 Blue | part of this mod |
| ⬜ Grey | the game |
| 🟩 Green | your hardware, Windows, and other software you install |
| 🟨 Yellow, dashed | optional |

## 1. The whole picture

```mermaid
flowchart TB
    BEP["BepInEx 5<br/>mod loader"]:::ext
    PAD["Controller"]:::ext
    WIN["Windows<br/>controller interfaces"]:::ext
    MOD["LFGamepad.dll<br/>this mod"]:::mod
    GAME["Lethal Fantasy"]:::game
    VR["LethalFantasy<br/>VirtualReality"]:::opt

    PAD <-->|"input, rumble"| WIN
    WIN <--> MOD
    BEP -->|"loads"| MOD
    MOD -->|"play and menus"| GAME
    GAME -->|"shakes and hits"| MOD
    VR -.->|"asks if a pad<br/>is connected"| MOD

    classDef mod fill:#2563eb,stroke:#1e40af,color:#ffffff
    classDef game fill:#6b7280,stroke:#374151,color:#ffffff
    classDef ext fill:#15803d,stroke:#14532d,color:#ffffff
    classDef opt fill:#fde68a,stroke:#b45309,color:#1f2937,stroke-dasharray:5 4
```

| Piece | Where it comes from | Needed |
|---|---|---|
| BepInEx 5 (x64) | its own release | yes |
| `LFGamepad.dll` | this repo, packed by `pack.sh` | yes |
| Controller | see the supported list in the [README](../README.md) | yes |
| Steam Input | Steam | only for the Steam Controller, Steam Deck, or other pads used through Steam |
| Handle With Care | its own release | optional: its touches and keys are put on the pad |
| LethalFantasy VirtualReality | its own release | optional: shows a button help line in its menu panel |

The mod needs no extra driver or library: it uses what Windows already has. The VR mod finds `Pad.Connected` and
`Pad.Kind` by reflection, so neither mod depends on the other. **Renaming those two fields breaks that link.**

## 2. From the controller to the game

```mermaid
flowchart TB
    X["Xbox and<br/>Steam Input pads"]:::ext
    J["DualShock 4, DualSense,<br/>generic pads"]:::ext
    P["Pad<br/>one common button layout"]:::mod
    Q{{"Is the mouse cursor locked?"}}:::ask
    K["GamepadKeys<br/>GamepadAxes<br/>GamepadTurn"]:::mod
    M["GamepadMenu<br/>Touchpad"]:::mod
    G["Move, turn, act"]:::game
    C["Move the cursor,<br/>click, scroll"]:::game

    X -->|"XInput, tried first"| P
    J -->|"Windows joystick API"| P
    P --> Q
    Q -->|"yes: playing"| K --> G
    Q -->|"no: in a menu"| M --> C

    classDef mod fill:#2563eb,stroke:#1e40af,color:#ffffff
    classDef game fill:#6b7280,stroke:#374151,color:#ffffff
    classDef ext fill:#15803d,stroke:#14532d,color:#ffffff
    classDef ask fill:#ede9fe,stroke:#6d28d9,color:#1f2937
```

- **Playing:** Harmony patches add the pad to the game's own key states, so keyboard and mouse keep working.
- **Menus:** the mod moves the real Windows cursor and sends real clicks, so every menu works without special support.
- **Why pads are read directly:** the game's input settings have no axis for the right stick.
- **Touchpad:** the joystick API does not report it, so a background thread reads it from the controller over USB.

## 3. Rumble

```mermaid
flowchart TB
    F["Giant footsteps"]:::game
    S["Camera shakes"]:::game
    D["Damage and<br/>knockbacks"]:::game
    R["Rumble<br/>mixes the pulses each frame"]:::mod
    X["Xbox and<br/>Steam Input pads"]:::ext
    P["DualShock 4<br/>and DualSense"]:::ext

    F --> R
    S --> R
    D --> R
    R -->|"XInput"| X
    R -->|"USB report (Ds4)"| P

    classDef mod fill:#2563eb,stroke:#1e40af,color:#ffffff
    classDef game fill:#6b7280,stroke:#374151,color:#ffffff
    classDef ext fill:#15803d,stroke:#14532d,color:#ffffff
```

Footsteps have their own patch because the game only shakes the camera when a giant is close. Their strength comes from
the giant's height and distance, so large ones are felt from further away.

## 4. Where to find it in the code

| File | Class | Job |
|---|---|---|
| `Plugin.cs` | `Plugin` | Settings and startup |
| `Gamepad.cs` | `Pad` | Reads the controller; moves the Windows cursor and sends clicks and keys |
| | `GamepadMenu` | Runs every frame: menu control, the pause button, and the rumble update |
| | `GamepadKeys` | Buttons to game actions |
| | `GamepadAxes` | Analog movement from the left stick |
| | `GamepadTurn` | Smooth or snap turning, and looking up and down, from the right stick |
| | `GamepadPrompts` | Adds the pad button to the game's prompts ("E / Square") |
| `HandleWithCare.cs` | `HandleWithCare` | In the lobby, holds the real mouse buttons and keys that mod reads |
| | `VrMod` | Asks the VR mod if VR is on |
| `Touchpad.cs` | `Touchpad` | DualShock 4 and DualSense touchpad as a mouse in menus |
| `Rumble.cs` | `Rumble` | Mixes the rumble pulses and sends them to the pad |
| | `Ds4` | Finds the DualShock 4 or DualSense and writes rumble to it over USB |
| | `RumbleOnFootstep`, `RumbleOnShake`, `RumbleOnEvents` | Patches that turn game events into rumble |

The game destroys plugin objects when it changes scenes. The mod therefore keeps its state in static classes, and its
per-frame work hangs on `Application.onBeforeRender` instead of a component's `Update`.
