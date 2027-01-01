# Zephyr 4.3.2 build

This is the firmware the keyboard runs. ZMK itself is still on Zephyr 4.1, so the build applies a
small port. ZMK does not support this combination: if something breaks, suspect the port first.

## What the port does

`zephyr.patch`
- Brings back the `kscan` driver API, which Zephyr removed after 4.1 and ZMK needs.
- Carries over the patches from ZMK's own Zephyr fork that this keyboard needs: board
  hook for keymaps, boot-mode retention, power management slots, Nordic header check option.
- Leaves out ZMK's "prepare pipeline overflow" Bluetooth patch: 4.3.2 has reworked that code.

`zmk.patch`
- Puts the Bluetooth name in the advertising data, since Zephyr no longer does it itself.

`build.sh`
- Keeps ZMK on the old USB stack, keeps the 4.1 Bluetooth receive stack size, and turns off
  development-only Bluetooth asserts.

`crash-recorder/`
- Restarts a half that crashes, and saves where it crashed. Added because the left half went
  silent on battery on 2027-01-01; the cause is not known yet.

## Build

GitHub runs the same script on every push. To build here, from PowerShell with Docker running
inside WSL (paths as WSL sees them), run setup once:

```powershell
docker run --rm -v /mnt/c/git/Zenith-ZMK:/repo:ro -v zenith-zmk-43:/w zmkfirmware/zmk-build-arm:stable bash /repo/zephyr-4.3/build.sh setup
```

Then, after every keymap change:

```powershell
docker run --rm -v /mnt/c/git/Zenith-ZMK:/repo:ro -v zenith-zmk-43:/w -v /mnt/c/git/Zenith-ZMK/firmware:/out zmkfirmware/zmk-build-arm:stable bash /repo/zephyr-4.3/build.sh
```

## Going back to 4.1

Commit `dcee9c8` is the same keymap on ZMK's supported Zephyr 4.1. Flash both halves, never mix
versions. Once ZMK moves past 4.1, drop this folder and use its normal build again.
