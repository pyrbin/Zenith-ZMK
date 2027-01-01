# Zenith: flashing and everyday use

## Flash new firmware

Files are in `firmware/`. Use another keyboard while doing this.

1. Plug one half in with USB and double-tap its reset button. A small USB drive appears.
2. Back up first: copy `CURRENT.UF2` from that drive to your PC, named after the half (left or right).
3. Copy `0_settings_reset.uf2` to the drive. It disappears by itself.
4. Do steps 1-3 for the other half.
5. Left half: double-tap reset, copy `1_zenith_left.uf2`.
6. Right half: double-tap reset, copy `2_zenith_right.uf2`.
7. Press reset once on both halves at about the same time. They find each other.

`0_settings_reset.uf2` erases all pairings. Later keymap updates only need steps 5 and 6.

To go back to your old firmware, flash your two backups the same way.

This is Zephyr 4.3. `firmware/zephyr-4.1-fallback/` has the same keymap on Zephyr 4.1, in case
something misbehaves. Flash both halves, never mix versions. How the firmware is built:
`zephyr-4.3/README.md`.

## Connect

Hold **Tab** (left thumb) and press a key on the right bottom row:

| Key | Does |
|---|---|
| `M` | Bluetooth device 1 |
| `,` | Bluetooth device 2 |
| `.` | Bluetooth device 3 |
| `?` | USB cable (left half) |
| `"` | Hold 1 second: forget the current Bluetooth device |

**First Bluetooth pairing in Windows**

1. Settings > Bluetooth & devices: remove any old "Zenith" or "TOTEM".
2. On the keyboard: Tab + `M`.
3. Windows: Add device > Bluetooth > **Zenith**.

If pairing fails, or it pairs but doesn't type: remove it in Windows, press Tab + `M`, hold Tab + `"` for
over a second, and pair again. The keyboard refuses a device it still remembers, so always
remove the pairing on both sides. Each half needs its own battery to work without cables.

## See the mode on screen

`indicator/ZenithMode.exe` shows a short message at the top of the screen each time game mode
switches, and a tray icon with the current mode. Start it by double-clicking; right-click the
tray icon to turn the sound off or quit. If the file is missing, run `indicator/build.cmd`.

It needs a game in borderless window mode, and firmware built with `zephyr-4.3/game-flag`.

## Symbols over Remote Desktop

If `@`, `$` or other combos still fail there: before connecting, open Show Options > Local
Resources > Keyboard and choose "On this computer". Alt+Tab and Windows-key shortcuts then act on
your own PC instead of the remote one.

## Change keys without flashing

ZMK Studio changes what a key does, live. It works over the USB cable only.

1. Plug in the left half and press Tab + `?` to type over USB. Studio gets no answer on Bluetooth.
2. Open <https://zmk.studio> in Chrome or Edge (or install the app).
3. Connect, and choose "Zenith".
4. When it says the keyboard is locked: hold Tab + `B` on the keyboard.
5. Click a key, pick what it should do, and save. Tab + `M` goes back to Bluetooth.

It can change single keys on every layer. Combos, hold timings and macros still need a new
firmware. Saved changes stay on the keyboard and win over the keymap in later firmware: use
"Restore Stock Settings" in Studio to go back to the keymap in this repository.

## Other keys

| Do this | Result |
|---|---|
| Hold Tab + ESC | Game layer on / off |
| Game layer: any key on the right half | Types it and leaves the game layer |
| Game layer: hold Tab + QWER / ASDF / ZB | 1-4 / 5-8 / 9 0 |
| Hold A or Ö + any letter, either hand | Capital letter |
| Tap the outer left thumb key | Delete the last word |
| Hold the outer left thumb key | Ctrl, for any key on either hand |
| Hold Enter + H J K L | Focus window (komorebi) |
| Hold Enter + QWER / ASDF | Workspace 1-4 / 5-8 |
| ...and hold the outer left thumb key too | Move the window there instead |
| Hold Enter + T / G / X | Float / monocle / flip layout |
| U + I together, then type `BOOT` | Left half into flashing mode |
