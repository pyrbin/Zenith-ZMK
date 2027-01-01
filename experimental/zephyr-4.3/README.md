# Zephyr 4.3.2 build (experimental)

ZMK officially runs on Zephyr 4.1. This builds the same keymap on 4.3.2 with a small port.
The normal build in `config/west.yml` and on GitHub stays on 4.1.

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

## Build

From PowerShell, with Docker running inside WSL (paths as WSL sees them):

```powershell
docker run --rm -v /mnt/c/git/Zenith-ZMK:/repo:ro -v zenith-zmk-43:/w zmkfirmware/zmk-build-arm:stable bash /repo/experimental/zephyr-4.3/build.sh setup
```

```powershell
docker run --rm -v /mnt/c/git/Zenith-ZMK:/repo:ro -v zenith-zmk-43:/w -v /mnt/c/git/Zenith-ZMK/firmware/zephyr-4.3-experimental:/out zmkfirmware/zmk-build-arm:stable bash /repo/experimental/zephyr-4.3/build.sh totem_left totem_right
```

Drop this folder once ZMK itself moves past Zephyr 4.1.
