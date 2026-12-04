#include "loris/lorawan.h"
#include "loris/loris.h"
#include "loris/models/capabilities.h"
#include "loris/models/function.h"
#include "loris/models/report.h"
#include "loris/models/sensor.h"
#include "loris/result.h"

#include <zephyr/device.h>
#include <zephyr/drivers/adc.h>
#include <zephyr/drivers/pwm.h>
#include <zephyr/drivers/sensor.h>
#include <zephyr/dt-bindings/pwm/pwm.h>
#include <zephyr/kernel.h>
#include <zephyr/logging/log.h>
#include <zephyr/lorawan/lorawan.h>
#include <zephyr/sleep.h>
#include <zephyr/sys/printk.h>

#define LORAWAN_DEV_EUI { 0x8E, 0x09, 0x80, 0xDE, 0x5B, 0xE1, 0x2A, 0xCB }
#define LORAWAN_JOIN_EUI { 0x9E, 0x18, 0x4E, 0x5B, 0x77, 0x55, 0x05, 0xC5 }
#define LORAWAN_APP_KEY                                                        \
  { 0x28, 0x7A, 0x02, 0x6D, 0x96, 0xD5, 0x9D, 0x7D,                            \
    0xE5, 0xBE, 0xF9, 0x2D, 0x82, 0xEF, 0x37, 0x4B }

LOG_MODULE_REGISTER(lorawan_main_test, LOG_LEVEL_INF);

#define REJOIN_RETRY_SECONDS 30

static const struct pwm_dt_spec servo = PWM_DT_SPEC_GET(DT_NODELABEL(servo));
static const uint32_t max_pulse = DT_PROP(DT_NODELABEL(servo), max_pulse);
const struct device* hx = DEVICE_DT_GET(DT_NODELABEL(hx711));

/* ===== Sensors ===== */
result_t report_weight(report_t* out, sensor_t* sensor) {
  LOG_INF("Reporting weight");

  int ret = sensor_sample_fetch(hx);
  if (ret != 0) {
    LOG_ERR("Fetching from sensor failed: %d", ret);
    return ERROR;
  }
  struct sensor_value val;
  ret = sensor_channel_get(hx, SENSOR_CHAN_VOLTAGE, &val);
  if (ret != 0) {
    LOG_ERR("Reading from sensor failed: %d", ret);
    return ERROR;
  }
  printk("val=%d.%06d \n", val.val1, val.val2);

  *out = (report_t){
    .sensor_id = sensor->id,
    .which_value = REPORT_VALUE_FLOAT,
    .value.float_val = 502,
  };

  return OK;
}

/* ===== Functions ===== */
result_t turn_on(void* unused) {
  if (!pwm_is_ready_dt(&servo)) {
    LOG_ERR("PWM servo device not ready");
    return ERROR;
  }

  int ret = pwm_set_pulse_dt(&servo, max_pulse);
  if (ret < 0) {
    LOG_ERR("pwm_set_pulse_dt failed: %d", ret);
    return ERROR;
  }

  return OK;
};

result_t turn_off(void* unused) {
  if (!pwm_is_ready_dt(&servo)) {
    LOG_ERR("PWM servo device not ready");
    return ERROR;
  }

  int ret = pwm_set_pulse_dt(&servo, 0);
  if (ret < 0) {
    LOG_ERR("pwm_set_pulse_dt failed: %d", ret);
    return ERROR;
  }

  return OK;
};

result_t turn_on_seconds(void* duration) {
  int seconds = *(int*)duration;

  if (!pwm_is_ready_dt(&servo)) {
    LOG_ERR("PWM servo device not ready");
    return ERROR;
  }

  int ret = pwm_set_pulse_dt(&servo, max_pulse);
  if (ret < 0) {
    LOG_ERR("pwm_set_pulse_dt failed: %d", ret);
    return ERROR;
  }

  k_sleep(K_SECONDS(seconds));

  ret = pwm_set_pulse_dt(&servo, 0);
  if (ret < 0) {
    LOG_ERR("pwm_set_pulse_dt failed: %d", ret);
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
  if (lr_lw_set_datarate(LORAWAN_DR_3) != LR_LW_OK) {
    LOG_ERR("Failed to set datarate!");
  }
  lr_lw_set_adr_mode(true);

  capabilities_t capabilities;

  capabilities_init(&capabilities, "food_dispenser", DEVICE_CLASS_A);
  capabilities_add_sensor(
      &capabilities,
      "weight_measure",
      "Weight of the item placed on the feeder",
      SENSOR_VALUE_TYPE_FLOAT,
      SENSOR_SEMANTICS_WEIGHT,
      "g",
      &report_weight,
      30
  );

  capabilities_add_function(
      &capabilities,
      "turn_on",
      "Turns on the the dispenser until stopped",
      FUNC_ARG_TYPE_VOID,
      &turn_on,
      10
  );
  capabilities_add_function(
      &capabilities,
      "turn_off",
      "Turns off the dispenser",
      FUNC_ARG_TYPE_VOID,
      &turn_off,
      10
  );

  capabilities_add_function(
      &capabilities,
      "turn_on_seconds",
      "Turn on the dispenser for <arg> seconds",
      FUNC_ARG_TYPE_INT,
      &turn_on_seconds,
      30
  );

  if (!setup_devices()) {
    return -1;
  }

  lr_start(&capabilities);

  return 0;
}
