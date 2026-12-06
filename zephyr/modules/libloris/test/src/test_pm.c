#include "loris/pm.h"
#include <zephyr/ztest.h>

ZTEST_SUITE(pm_locks, NULL, NULL, NULL, NULL, NULL);

ZTEST(pm_locks, test_locks_and_unlocks) {
  lr_pm_lock_get();
  zassert_equal(lr_pm_lock_put(), LR_PM_OK);
}

ZTEST(pm_locks, test_unlock_with_no_prior_lock) {
  zassert_equal(lr_pm_lock_put(), LR_PM_ERR_NO_LOCK_TO_PUT);
}

ZTEST(pm_locks, test_too_many_unlocks) {
  lr_pm_lock_get();
  zassert_equal(lr_pm_lock_put(), LR_PM_OK);
  zassert_equal(lr_pm_lock_put(), LR_PM_ERR_NO_LOCK_TO_PUT);
}
