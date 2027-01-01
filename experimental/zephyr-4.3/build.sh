#!/bin/bash
# Builds the Zenith firmware on Zephyr 4.3.2, which ZMK does not support yet.
# Run in the zmkfirmware/zmk-build-arm:stable image with:
#   /repo  this repository (read-only)   /w  an empty volume, kept between runs
#   /out   where the .uf2 files go
# Arguments: "setup", or the targets to build (totem_left totem_right settings_reset)
set -e
here=/repo/experimental/zephyr-4.3
git config --global --add safe.directory '*'
mkdir -p /w; cd /w
python3 -c 'import jsonschema' 2>/dev/null || (apt-get update -qq; apt-get install -y -qq python3-jsonschema) >/dev/null 2>&1

if [ "$1" = setup ]; then
  rm -rf config; cp -r /repo/config config
  # Same pins as config/west.yml, with Zephyr and its modules swapped for 4.3.2.
  python3 - <<'P'
import yaml
m = yaml.safe_load(open('config/west.yml'))['manifest']
m['remotes'].append({'name': 'zephyrproject-rtos', 'url-base': 'https://github.com/zephyrproject-rtos'})
keep = []
for p in m['projects']:
    if 'url' in p and p['name'] not in ('lvgl', 'zmk-studio-messages'):
        continue
    if p['name'] == 'zephyr':
        p['remote'], p['revision'] = 'zephyrproject-rtos', 'v4.3.2'
        p['import']['name-allowlist'] = ['cmsis', 'cmsis_6', 'hal_nordic', 'mbedtls']
    keep.append(p)
m['projects'] = keep
yaml.safe_dump({'manifest': m}, open('config/west.yml', 'w'), sort_keys=False)
P
  [ -d .west ] || west init -l config
  for r in zephyr zmk; do [ -d $r ] && { git -C $r reset -q --hard; git -C $r clean -qfd; }; done
  west update -o=--depth=1 -n
  git -C zephyr apply $here/zephyr.patch
  git -C zmk apply $here/zmk.patch
  exit
fi

# Take the latest keymap, but keep the 4.3.2 west.yml made by setup.
cp config/west.yml /tmp/west.yml; cp -r /repo/config/. config/; cp /tmp/west.yml config/west.yml

west zephyr-export >/dev/null 2>&1
# ZMK uses the old USB stack; 4.3 switches the new one on by default.
# Bluetooth: keep the 4.1 receive stack size, and leave out development-only asserts,
# which would crash the keyboard.
for t in "$@"; do
  west build -p -s zmk/app -d build/$t -b xiao_ble//zmk -o=-j${JOBS:-4} -- -DZMK_CONFIG=/w/config -DSHIELD=$t -DCONFIG_USB_DEVICE_STACK_NEXT=n \
    -DCONFIG_BT_RX_STACK_SIZE=2200 -DCONFIG_BT_CTLR_ASSERT_DEBUG=n
  cp build/$t/zephyr/zmk.uf2 /out/$t.uf2
done
