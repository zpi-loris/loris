#ifndef LORIS_PM_H
#define LORIS_PM_H

#include <zephyr/pm/policy.h>
#include <zephyr/pm/state.h>

#ifdef CONFIG_PM
/*
 * @brief Takes the power management lock which prevents the device from going
 * to sleep. Useful when you need to ensure proper functionality in a
 * long-running async function call.
 */
void lr_pm_lock_get();

/*
 * @brief Releases the power management lock to allow the device to
 * go to sleep
 */
void lr_pm_lock_put();
#endif

#endif
