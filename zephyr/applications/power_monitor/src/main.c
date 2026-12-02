/*
 * Copyright (c) 2026 Tomasz Gadziński
 *
 * SPDX-License-Identifier: MIT
 */
#include <zephyr/device.h>
#include <zephyr/drivers/sensor.h>
#include <zephyr/kernel.h>
#include <zephyr/logging/log.h>
#include <zephyr/timing/timing.h>

LOG_MODULE_REGISTER(power_monitor, LOG_LEVEL_DBG);

#define FETCH_RETRY_MS 10

static const struct device* ina = DEVICE_DT_GET(DT_ALIAS(ina226));

K_TIMER_DEFINE(sample_timer, NULL, NULL);

void spin() {
  LOG_INF("Spinning forever...");
  while (1) {
    k_sleep(K_SECONDS(10));
  }
}

int main(void) {
  if (!device_is_ready(ina)) {
    LOG_ERR("INA226 is not ready!");
    spin();
  }

  int64_t period_usec = (1e6 / CONFIG_POWER_MONITOR_FREQ_HZ);
  LOG_INF(
      "Sampling freq = %d Hz -> period = %lld us",
      CONFIG_POWER_MONITOR_FREQ_HZ,
      period_usec
  );

  k_timer_start(&sample_timer, K_USEC(period_usec), K_USEC(period_usec));

  LOG_INF("COUNTER,UPTIME [us],V_SHUNT [mV],V_BUS[V],CURRENT [mA],POWER [W]");

  int rc;
  uint64_t ctr = 0;
  while (true) {
    k_timer_status_sync(&sample_timer);

    ctr++;
    int64_t timestamp_us = k_cyc_to_us_floor64(k_cycle_get_64());
    rc = sensor_sample_fetch(ina);
    if (rc != 0) {
      LOG_WRN("Failed to fetch INA226 data: errno=%d", rc);
      k_sleep(K_MSEC(FETCH_RETRY_MS));
      continue;
    }

    struct sensor_value vshunt = { 0 }, vbus = { 0 }, current = { 0 },
                        power = { 0 };
    rc = sensor_channel_get(ina, SENSOR_CHAN_VSHUNT, &vshunt);
    if (rc != 0) {
      LOG_WRN("Failed to read VSHUNT: errno=%d", rc);
    }

    rc = sensor_channel_get(ina, SENSOR_CHAN_VOLTAGE, &vbus);
    if (rc != 0) {
      LOG_WRN("Failed to read VBUS: errno=%d", rc);
    }

    rc = sensor_channel_get(ina, SENSOR_CHAN_CURRENT, &current);
    if (rc != 0) {
      LOG_WRN("Failed to read current: errno=%d", rc);
    }

    rc = sensor_channel_get(ina, SENSOR_CHAN_POWER, &power);
    if (rc != 0) {
      LOG_WRN("Failed to read power: errno=%d", rc);
    }

    if (ctr == 5) {
      spin();
    }

    printk(
        "%llu,%lld,%f,%f,%f,%f\n",
        ctr,
        timestamp_us,
        sensor_value_to_double(&vshunt),
        sensor_value_to_double(&vbus),
        sensor_value_to_double(&current),
        sensor_value_to_double(&power)
    );
  }
}
