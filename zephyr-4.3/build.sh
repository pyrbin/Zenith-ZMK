#!/bin/bash
# Builds the Zenith firmware. Zephyr 4.3.2 needs two patches, because ZMK itself is still on 4.1.
# Run in the zmkfirmware/zmk-build-arm:stable image with:
#   /repo  this repository (read-only)   /w  a volume, kept between runs
#   /out   where the .uf2 files go
# Arguments: "setup" (first time, and after changing west.yml or a patch), or the targets to
# build. No arguments builds all three.
set -e
here=/repo/zephyr-4.3
git config --global --add safe.directory '*'
cd /w
python3 -c 'import jsonschema' 2>/dev/null || (apt-get update -qq; apt-get install -y -qq python3-jsonschema) >/dev/null 2>&1
rm -rf config; cp -r /repo/config config

if [ "$1" = setup ]; then
  [ -d .west ] || west init -l config
  for r in zephyr zmk; do [ ! -d $r ] || { git -C $r reset -q --hard; git -C $r clean -qfd; }; done
  west update -o=--depth=1 -n
  git -C zephyr apply $here/zephyr.patch
  git -C zmk apply $here/zmk.patch
  exit
fi

west zephyr-export >/dev/null 2>&1
# ZMK uses the old USB stack; 4.3 switches the new one on by default.
# Bluetooth: keep the 4.1 receive stack size, and leave out development-only asserts,
# which would crash the keyboard.
[ $# -gt 0 ] || set -- settings_reset totem_left totem_right
for t in "$@"; do
  case $t in
    settings_reset) name=0_settings_reset ;;
    totem_left) name=1_zenith_left ;;
    totem_right) name=2_zenith_right ;;
    *) echo "unknown target: $t"; exit 1 ;;
  esac
  # ZMK Studio (change keys without flashing) runs on the left half, over USB only.
  studio=(); [ $t != totem_left ] || studio=(-S studio-rpc-usb-uart)
  west build -p -s zmk/app -d build/$t -b xiao_ble//zmk "${studio[@]}" -o=-j${JOBS:-4} -- -DZMK_CONFIG=/w/config -DSHIELD=$t \
    -DCONFIG_USB_DEVICE_STACK_NEXT=n -DCONFIG_BT_RX_STACK_SIZE=2200 -DCONFIG_BT_CTLR_ASSERT_DEBUG=n \
    "-DZMK_EXTRA_MODULES=$here/crash-recorder;$here/game-flag" -DCONFIG_THREAD_NAME=y \
    ${studio:+-DCONFIG_ZMK_STUDIO=y -DCONFIG_ZMK_STUDIO_TRANSPORT_BLE=n}
  cp build/$t/zephyr/zmk.uf2 /out/$name.uf2
done
