/*
 * Copyright (c) 2026 Tomasz Gadziński
 *
 * SPDX-License-Identifier: MIT
 */
#include "loris/lorawan.h"
#include "loris/loris.h"
#include "loris/models/capabilities.h"
#include "loris/models/function.h"

#include <zephyr/drivers/pwm.h>
#include <zephyr/drivers/sensor.h>
#include <zephyr/logging/log.h>
#include <zephyr/lorawan/lorawan.h>
#include <zephyr/pm/policy.h>
#include <zephyr/pm/state.h>

LOG_MODULE_REGISTER(plant_irrigator, LOG_LEVEL_INF);

static uint8_t LORAWAN_DEV_EUI[] = { 0x53, 0x2e, 0x68, 0x11,
                                     0x3e, 0xdc, 0x43, 0x23 };
static uint8_t LORAWAN_JOIN_EUI[] = { 0x6c, 0x2a, 0xbb, 0x9d,
                                      0x14, 0x6e, 0x31, 0xfe };
static uint8_t LORAWAN_APP_KEY[] = { 0xd8, 0x3c, 0x9d, 0x77, 0x8f, 0x58,
                                     0x78, 0xd5, 0xff, 0xa0, 0xdf, 0xf1,
                                     0x33, 0xf7, 0x97, 0xa5 };

static const struct pwm_dt_spec pump = PWM_DT_SPEC_GET(DT_ALIAS(pump));

static const uint8_t REJOIN_RETRY_SECONDS = 5;
static const uint8_t RAMP_UP_DELAY_MSEC = 10;
static const uint8_t RAMP_DOWN_DELAY_MSEC = 10;
static const uint16_t ENSURE_PUMP_OFF_RETRY_MSECS = 500;
static const uint8_t MAX_PWM_DUTY_PERC = 100;

#ifdef CONFIG_PM
static void pm_lock_get() {
  pm_policy_state_lock_get(PM_STATE_SUSPEND_TO_IDLE, PM_ALL_SUBSTATES);
  pm_policy_state_lock_get(PM_STATE_STANDBY, PM_ALL_SUBSTATES);
  pm_policy_state_lock_get(PM_STATE_SUSPEND_TO_RAM, PM_ALL_SUBSTATES);
  pm_policy_state_lock_get(PM_STATE_SUSPEND_TO_DISK, PM_ALL_SUBSTATES);
  pm_policy_state_lock_get(PM_STATE_SOFT_OFF, PM_ALL_SUBSTATES);
}

static void pm_lock_put() {
  pm_policy_state_lock_put(PM_STATE_SUSPEND_TO_IDLE, PM_ALL_SUBSTATES);
  pm_policy_state_lock_put(PM_STATE_STANDBY, PM_ALL_SUBSTATES);
  pm_policy_state_lock_put(PM_STATE_SUSPEND_TO_RAM, PM_ALL_SUBSTATES);
  pm_policy_state_lock_put(PM_STATE_SUSPEND_TO_DISK, PM_ALL_SUBSTATES);
  pm_policy_state_lock_put(PM_STATE_SOFT_OFF, PM_ALL_SUBSTATES);
}
#endif

static bool is_pump_locked = false;
static void lock_pump(void) {
  if (!is_pump_locked) {
#ifdef CONFIG_PM
    pm_lock_get();
#endif
    is_pump_locked = true;
  }
}

static void unlock_pump(void) {
  if (is_pump_locked) {
#ifdef CONFIG_PM
    pm_lock_put();
#endif
    is_pump_locked = false;
  }
}

bool set_power_duty_cycle(const struct pwm_dt_spec* pump, int32_t perc) {
  uint8_t perc_clamped = CLAMP(perc, 0, MAX_PWM_DUTY_PERC);

  // pulse = period * duty_cycle / 100
  //
  // by inverting the order of operations below we avoid floating point
  // arithmetic
  uint32_t pulse = pump->period / 100 * perc_clamped;

  return pwm_set_pulse_dt(pump, pulse) == 0 ? true : false;
}

void ensure_pump_off(void) {
  LOG_INF("Ensuring the pump is off...");

  while (true) {
    if (set_power_duty_cycle(&pump, 0)) {
      LOG_INF("Correctly turned off the pump.");
      unlock_pump();
      return;
    }

    LOG_WRN(
        "Failed to turn off the pump. Retrying in %d milliseconds...",
        ENSURE_PUMP_OFF_RETRY_MSECS
    );
    k_sleep(K_MSEC(ENSURE_PUMP_OFF_RETRY_MSECS));
  }
}

bool turn_on(const struct pwm_dt_spec* pump) {
  lock_pump();
  for (int i = 0; i <= MAX_PWM_DUTY_PERC; i++) {
    LOG_INF("Setting power to %d", i);

    if (!set_power_duty_cycle(pump, i)) {
      LOG_WRN("While turning ON: failed to set power to %d%%", i);
      ensure_pump_off();
      return false;
    };

    k_msleep(RAMP_UP_DELAY_MSEC);
  }

  return true;
}

bool turn_off(const struct pwm_dt_spec* pump) {
  unlock_pump();
  for (int i = MAX_PWM_DUTY_PERC; i >= 0; i--) {
    LOG_INF("Setting power to %d", i);

    if (!set_power_duty_cycle(pump, i)) {
      LOG_WRN("While turning OFF: failed to set power to %d%%", i);
      ensure_pump_off();
      return false;
    }

    k_msleep(RAMP_DOWN_DELAY_MSEC);
  }

  return true;
}

result_t function_turn_on_pump(void* _) {
  LOG_INF("turn_on_pump called.");

  LOG_INF("Turning on the pump...");
  if (!turn_on(&pump)) {
    LOG_WRN("Failed to turn on the pump!");
    return ERROR;
  }

  LOG_INF("Pump successfully turned on.");
  return OK;
}

result_t function_turn_off_pump(void* _) {
  LOG_INF("turn_off_pump called.");

  LOG_INF("Turning off the pump...");
  if (!turn_off(&pump)) {
    LOG_WRN("Failed to turn off the pump!");
    return ERROR;
  }

  LOG_INF("Pump successfully turned off.");
  return OK;
}

result_t function_turn_on_pump_for_secs(void* v_secs) {
  LOG_INF("Turn on pump for N seconds called.");

  int32_t secs = *(int32_t*)v_secs;
  secs = MAX(0, secs);

  LOG_INF("Turning on the pump for %d seconds...", secs);
  if (!turn_on(&pump)) {
    LOG_WRN("Failed to turn on the pump!");
    return ERROR;
  }

  k_sleep(K_SECONDS(secs));

  if (!turn_off(&pump)) {
    LOG_WRN("Failed to turn off the pump!");
    return ERROR;
  }

  return OK;
}

bool setup_devices(void) {
  LOG_INF("Setting up devices");

  if (!pwm_is_ready_dt(&pump)) {
    LOG_ERR("Motor is not ready!");
    return false;
  }

  ensure_pump_off();

  LOG_INF("Devices setup finished successfully");
  return true;
}

int main() {
  lr_lw_join_otaa_config_t cfg = {
    .dev_eui = LORAWAN_DEV_EUI,
    .join_eui = LORAWAN_JOIN_EUI,
    .app_key = LORAWAN_APP_KEY,
    .nwk_key = LORAWAN_APP_KEY,
  };

  while (lr_lw_join_otaa(&cfg, LORAWAN_REGION_EU868) != LR_LW_OK) {
    LOG_ERR("Joining LoRaWAN failed. Trying again in %i", REJOIN_RETRY_SECONDS);
    k_sleep(K_SECONDS(REJOIN_RETRY_SECONDS));
  }

  lr_lw_set_adr_mode(false);
  if (lr_lw_set_datarate(LORAWAN_DR_5) != LR_LW_OK) {
    LOG_ERR("Failed to set datarate!");
  }

  setup_devices();

  capabilities_t capabilities;
  capabilities_init(&capabilities, "plant-irrigator", DEVICE_CLASS_A);

  capabilities_add_function(
      &capabilities,
      "turn_on_pump",
      "",
      FUNC_ARG_TYPE_VOID,
      &function_turn_on_pump,
      -1
  );

  capabilities_add_function(
      &capabilities,
      "turn_off_pump",
      "",
      FUNC_ARG_TYPE_VOID,
      &function_turn_off_pump,
      -1
  );

  capabilities_add_function(
      &capabilities,
      "turn_on_pump_n_secs",
      "Turn on the pump for N seconds.",
      FUNC_ARG_TYPE_INT,
      &function_turn_on_pump_for_secs,
      -1
  );

  LOG_INF("Starting main loop");
  lr_start(&capabilities);

  return 0;
}
