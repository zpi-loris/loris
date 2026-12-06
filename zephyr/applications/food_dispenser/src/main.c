#include "loris/lorawan.h"
#include "loris/loris.h"
#include "loris/models/capabilities.h"
#include "loris/models/function.h"
#include "loris/models/report.h"
#include "loris/models/sensor.h"
#include "loris/pm.h"
#include "loris/result.h"
#include "loris/utils.h"

#include <zephyr/device.h>
#include <zephyr/drivers/adc.h>
#include <zephyr/drivers/pwm.h>
#include <zephyr/drivers/sensor.h>
#include <zephyr/dt-bindings/pwm/pwm.h>
#include <zephyr/kernel.h>
#include <zephyr/logging/log.h>
#include <zephyr/lorawan/lorawan.h>
#include <zephyr/pm/policy.h>
#include <zephyr/pm/state.h>
#include <zephyr/sleep.h>
#include <zephyr/sys/printk.h>

#define LORAWAN_DEV_EUI { 0xC1, 0x01, 0x9A, 0xE8, 0x69, 0x8E, 0xCE, 0xEB }
#define LORAWAN_JOIN_EUI { 0x50, 0x60, 0xAC, 0x5B, 0xD9, 0xB5, 0x0B, 0xB1 }
#define LORAWAN_APP_KEY                                                        \
  { 0xB9, 0x2B, 0x9B, 0x41, 0x34, 0xC1, 0xD2, 0x0E,                            \
    0xC4, 0x34, 0x73, 0x46, 0x20, 0x92, 0x89, 0xB2 }

LOG_MODULE_REGISTER(lorawan_main_test, LOG_LEVEL_INF);

#define REJOIN_RETRY_SECONDS 30

static const struct pwm_dt_spec servo = PWM_DT_SPEC_GET(DT_NODELABEL(servo));
static const uint32_t max_pulse = DT_PROP(DT_NODELABEL(servo), max_pulse);
const struct device* hx = DEVICE_DT_GET(DT_NODELABEL(hx711));

bool servo_running = false;
bool is_calibrating = false;

float tare = 0;
capabilities_t capabilities;

/* ===== Sensors ===== */
bool get_weight(struct sensor_value* val) {
  int ret = sensor_sample_fetch(hx);
  if (ret != 0) {
    LOG_ERR("Fetching from sensor failed: %d", ret);
    return false;
  }
  ret = sensor_channel_get(hx, SENSOR_CHAN_VOLTAGE, val);
  if (ret != 0) {
    LOG_ERR("Reading from sensor failed: %d", ret);
    return false;
  }
  return true;
}

result_t report_weight(report_t* out, sensor_t* sensor) {
  LOG_INF("Reporting weight");

  if (is_calibrating) {
    LOG_WRN("Not reporting as the weight is being calibrated");
    return ERROR;
  }

  struct sensor_value val;
  if (!get_weight(&val)) {
    return ERROR;
  };

  float measure = (sensor_value_to_float(&val) - tare) * 200000000;

  if (measure < 0) {
    measure *= -1;
  }

  *out = (report_t){ .sensor_id = sensor->id,
                     .which_value = REPORT_VALUE_FLOAT,
                     .value.float_val = measure };

  return OK;
}

/* ===== Functions ===== */
bool turn_on_servo() {
  if (!pwm_is_ready_dt(&servo)) {
    LOG_ERR("PWM servo device not ready");
    return false;
  }

  int ret = pwm_set_pulse_dt(&servo, max_pulse);
  if (ret < 0) {
    LOG_ERR("pwm_set_pulse_dt failed: %d", ret);
    return false;
  }
  if (servo_running == false) {
    lr_pm_lock_get();
    servo_running = true;
  }
  return true;
}

bool turn_off_servo() {
  if (!pwm_is_ready_dt(&servo)) {
    LOG_ERR("PWM servo device not ready");
    return false;
  }

  int ret = pwm_set_pulse_dt(&servo, 0);
  if (ret < 0) {
    LOG_ERR("pwm_set_pulse_dt failed: %d", ret);
    return false;
  }
  if (servo_running == true) {
    lr_pm_lock_put();
    servo_running = false;
  }
  return true;
}

result_t tare_weight(void* unused) {
  is_calibrating = true;
  struct sensor_value val;
  tare = 0;

  for (int i = 0; i < 5; i++) {
    if (!get_weight(&val)) {
      is_calibrating = false;
      return ERROR;
    }
    k_sleep(K_SECONDS(3));
    tare += sensor_value_to_float(&val);
  }
  tare /= 5;

  LOG_INF("Calibrated weight, new tare is %f", (double)tare);
  is_calibrating = false;
  return OK;
}

result_t turn_on(void* wake_timeout) {
  if (!turn_on_servo()) {
    turn_off_servo();
    return ERROR;
  }
  int int_wake = *(int*)wake_timeout;
  if (int_wake > 0) {
    function_t* callback;
    if (get_function(&callback, &capabilities, 0) == ERROR) {
      turn_off_servo();
      return ERROR;
    }
    callback->wake_interval_sec = int_wake;
  }

  return OK;
};

result_t turn_off(void* wake_timeout) {
  if (!turn_off_servo()) {
    return ERROR;
  }
  int int_wake = *(int*)wake_timeout;
  if (int_wake > 0) {
    function_t* callback;
    if (get_function(&callback, &capabilities, 1) == ERROR) {
      return ERROR;
    }
    callback->wake_interval_sec = int_wake;
  }
  return OK;
};

result_t turn_on_n_seconds(void* duration) {
  int seconds = *(int*)duration;

  if (!turn_on_servo()) {
    return ERROR;
  }

  LOG_DBG("Going to sleep for %d seconds", seconds);
  k_sleep(K_SECONDS(seconds));

  if (!turn_off_servo()) {
    return ERROR;
  }
  return OK;
};

/* ==== Setup ==== */
bool setup_devices(void) {
  LOG_INF("Setting up devices");

  LOG_INF("Setting up servo");
  if (!pwm_is_ready_dt(&servo)) {
    LOG_ERR("Servo is not ready!");
    return false;
  }

  if (!device_is_ready(hx)) {
    printk("HX711 is not ready");
    return 0;
  }

  LOG_INF("Devices setup finished successfully");
  return true;
}

int main() {

  uint8_t dev_eui[] = LORAWAN_DEV_EUI;
  uint8_t join_eui[] = LORAWAN_JOIN_EUI;
  uint8_t app_key[] = LORAWAN_APP_KEY;

  lr_lw_join_otaa_config_t cfg = {
    .dev_eui = dev_eui,
    .join_eui = join_eui,
    .app_key = app_key,
    .nwk_key = app_key,
  };

  while (lr_lw_join_otaa(&cfg, LORAWAN_REGION_EU868) != LR_LW_OK) {
    LOG_ERR("Joining LoRaWAN failed. Trying again in %i", REJOIN_RETRY_SECONDS);
    k_sleep(K_SECONDS(REJOIN_RETRY_SECONDS));
  }

  lr_lw_set_adr_mode(false);
  if (lr_lw_set_datarate(LORAWAN_DR_5) != LR_LW_OK) {
    LOG_ERR("Failed to set datarate!");
  }
  lr_lw_set_adr_mode(true);

  capabilities_init(&capabilities, "food_dispenser", DEVICE_CLASS_A);
  capabilities_add_sensor(
      &capabilities,
      "weight_measure",
      "Measure feeder item weight",
      SENSOR_VALUE_TYPE_FLOAT,
      SENSOR_SEMANTICS_WEIGHT,
      "g",
      &report_weight,
      30
  );

  capabilities_add_function(
      &capabilities,
      "turn_on",
      "Turn on dispenser",
      FUNC_ARG_TYPE_INT,
      &turn_on,
      0
  );

  capabilities_add_function(
      &capabilities,
      "turn_off",
      "Turn off dispenser",
      FUNC_ARG_TYPE_INT,
      &turn_off,
      0
  );

  capabilities_add_function(
      &capabilities,
      "turn_on_n_seconds",
      "Turn on dispenser for <arg> seconds",
      FUNC_ARG_TYPE_INT,
      &turn_on_n_seconds,
      0
  );

  capabilities_add_function(
      &capabilities,
      "tare",
      "Tare weight sensor",
      FUNC_ARG_TYPE_VOID,
      &tare_weight,
      0
  );

  if (!setup_devices()) {
    return -1;
  }

  lr_start(&capabilities);

  return 0;
}
