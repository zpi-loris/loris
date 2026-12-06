#ifndef LORIS_PM_H
#define LORIS_PM_H

/**
 * @brief An enum representing all possible loris PM return results.
 */
typedef enum lr_pm_result {
  LR_PM_OK = 0,

  /**
   * No locks to put - possibly called without calling lr_pm_lock_get() first.
   */
  LR_PM_ERR_NO_LOCK_TO_PUT,
} lr_pm_result_t;

#if defined(CONFIG_PM) || defined(CONFIG_LORIS_TEST)
/*
 * @brief Takes the power management lock which prevents the device from going
 * to sleep. Useful when you need to ensure proper functionality in a
 * long-running async function call.
 */
void lr_pm_lock_get();

/*
 * @brief Releases the power management lock to allow the device to
 * go to sleep
 *
 * @return Result of the put operation.
 * @retval LR_PM_OK                     Successfully released (put) the lock.
 * @retval LR_PM_ERR_NO_LOCK_TO_PUT     No lock to release. Maybe it was
 * released somewhere else in the code or lr_pm_lock_get was never called.
 */
lr_pm_result_t lr_pm_lock_put();
#endif

#endif
