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

To go back, flash your two backups the same way.

**Zephyr 4.3 version:** `firmware/zephyr-4.3-experimental/` has the same keymap on Zephyr 4.3.2.
Try the normal files first. Then flash both halves with the 4.3 files (never mix versions), and
go back to the normal files if anything misbehaves. See `experimental/zephyr-4.3/README.md`.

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

## Other keys

| Do this | Result |
|---|---|
| Hold ESC (0.35 s) | Game layer on / off |
| Game layer: hold Tab + QWER / ASDF / ZB | 1-4 / 5-8 / 9 0 |
| Hold A or Ö + any letter, either hand | Capital letter |
| Tap the outer left thumb key | Delete the last word |
| Hold the outer left thumb key | Ctrl, for any key on either hand |
| Hold Enter + H J K L | Focus window (komorebi) |
| Hold Enter + QWER / ASDF | Workspace 1-4 / 5-8 |
| ...and hold the outer left thumb key too | Move the window there instead |
| Hold Enter + T / G / X | Float / monocle / flip layout |
| U + I together, then type `BOOT` | Left half into flashing mode |
