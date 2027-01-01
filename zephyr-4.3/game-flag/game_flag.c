/*
 * Holds an unassigned media key (consumer 0xFF) as long as game mode is on, so the PC program in
 * indicator/ can show it. Windows and games ignore that key. It follows the layer itself, so the
 * PC can never show another mode than the keyboard is in.
 */
#include <zephyr/kernel.h>
#include <dt-bindings/zmk/hid_usage_pages.h>
#include <dt-bindings/zmk/hid_usage.h>
#include <dt-bindings/zmk/modifiers.h>
#include <zmk/event_manager.h>
#include <zmk/keymap.h>
#include <zmk/events/endpoint_changed.h>
#include <zmk/events/keycode_state_changed.h>
#include <zmk/events/layer_state_changed.h>

#define GAME_LAYER 2 /* GAME in config/totem.keymap */
#define GAME_FLAG ZMK_HID_USAGE(HID_USAGE_CONSUMER, 0xFF)

static int game_flag_listener(const zmk_event_t *eh) {
    static bool held;
    if (as_zmk_endpoint_changed(eh)) {
        held = false; /* ZMK lets go of every key when it moves between USB and Bluetooth */
    }
    bool game = zmk_keymap_layer_active(GAME_LAYER);
    if (game != held) {
        held = game;
        raise_zmk_keycode_state_changed_from_encoded(GAME_FLAG, game, k_uptime_get());
    }
    return ZMK_EV_EVENT_BUBBLE;
}

ZMK_LISTENER(game_flag, game_flag_listener);
ZMK_SUBSCRIPTION(game_flag, zmk_layer_state_changed);
ZMK_SUBSCRIPTION(game_flag, zmk_endpoint_changed);
