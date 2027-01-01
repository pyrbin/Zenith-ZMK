/*
 * Restart after a crash instead of freezing, and keep a record of it.
 *
 * Records (each start and each crash, never key presses) go to one unused flash page past the
 * firmware. Read them by copying CURRENT.UF2 from the flashing drive and running read.py on it.
 * shortcut: the page is never erased, so recording stops after 64 records; restarting goes on.
 */
#include <zephyr/kernel.h>
#include <zephyr/fatal.h>
#include <zephyr/init.h>
#include <zephyr/sys/reboot.h>
#include <string.h>
#include <soc.h>
#define PAGE 0xE8000u
#define SLOTS (4096u / 64u)
#define MAGIC 0xC4A54106u
struct rec { uint32_t magic, reason, pc, lr, xpsr, r0, cfsr, bfar, uptime; char thread[28]; };
BUILD_ASSERT(sizeof(struct rec) == 64);
static const struct rec *slot(int i) { return (const struct rec *)(PAGE + i * 64u); }
static void save(const struct rec *r) {
    for (int i = 0; i < SLOTS; i++) {
        if (slot(i)->magic != 0xFFFFFFFFu) { continue; }
        NRF_NVMC->CONFIG = 1; while (!NRF_NVMC->READY) { }
        for (int w = 0; w < 16; w++) { ((volatile uint32_t *)slot(i))[w] = ((const uint32_t *)r)[w]; while (!NRF_NVMC->READY) { } }
        NRF_NVMC->CONFIG = 0; break;
    }
}
void k_sys_fatal_error_handler(unsigned int reason, const struct arch_esf *esf) {
    (void)irq_lock();
    struct rec r = {.magic = MAGIC, .reason = reason, .cfsr = SCB->CFSR, .bfar = SCB->BFAR, .uptime = k_uptime_get_32()};
    if (esf) { r.pc = esf->basic.pc; r.lr = esf->basic.lr; r.xpsr = esf->basic.xpsr; r.r0 = esf->basic.a1; }
    const char *n = k_is_in_isr() ? "ISR" : k_thread_name_get(k_current_get());
    strncpy(r.thread, n ? n : "?", sizeof(r.thread) - 1);
    save(&r);
    sys_reboot(SYS_REBOOT_WARM);
}
static int start(void) {
    struct rec r = {.magic = MAGIC, .reason = 0xB007, .r0 = NRF_POWER->RESETREAS, .thread = "start"};
    unsigned int key = irq_lock(); save(&r); irq_unlock(key); return 0;
}
SYS_INIT(start, APPLICATION, 99);
