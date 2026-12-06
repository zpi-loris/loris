#include "loris/pm.h"

#include <zephyr/logging/log.h>
#include <zephyr/pm/policy.h>
#include <zephyr/pm/state.h>

#if defined(CONFIG_PM) || defined(CONFIG_LORIS_TEST)

LOG_MODULE_REGISTER(lr_pm, LOG_LEVEL_DBG);

static K_MUTEX_DEFINE(lock_mutex);

static uint16_t lock_cnt = 0;

void lr_pm_lock_get() {
  k_mutex_lock(&lock_mutex, K_FOREVER);

  lock_cnt++;

  pm_policy_state_lock_get(PM_STATE_SUSPEND_TO_IDLE, PM_ALL_SUBSTATES);
  pm_policy_state_lock_get(PM_STATE_STANDBY, PM_ALL_SUBSTATES);
  pm_policy_state_lock_get(PM_STATE_SUSPEND_TO_RAM, PM_ALL_SUBSTATES);
  pm_policy_state_lock_get(PM_STATE_SUSPEND_TO_DISK, PM_ALL_SUBSTATES);
  pm_policy_state_lock_get(PM_STATE_SOFT_OFF, PM_ALL_SUBSTATES);

  k_mutex_unlock(&lock_mutex);
}

lr_pm_result_t lr_pm_lock_put() {
  k_mutex_lock(&lock_mutex, K_FOREVER);

  if (lock_cnt == 0) {
    LOG_WRN("Couldn't put the lock - counter=%d", lock_cnt);
    k_mutex_unlock(&lock_mutex);
    return LR_PM_ERR_NO_LOCK_TO_PUT;
  }

  pm_policy_state_lock_put(PM_STATE_SUSPEND_TO_IDLE, PM_ALL_SUBSTATES);
  pm_policy_state_lock_put(PM_STATE_STANDBY, PM_ALL_SUBSTATES);
  pm_policy_state_lock_put(PM_STATE_SUSPEND_TO_RAM, PM_ALL_SUBSTATES);
  pm_policy_state_lock_put(PM_STATE_SUSPEND_TO_DISK, PM_ALL_SUBSTATES);
  pm_policy_state_lock_put(PM_STATE_SOFT_OFF, PM_ALL_SUBSTATES);

  lock_cnt--;
  k_mutex_unlock(&lock_mutex);
  return LR_PM_OK;
}

#endif
