#include "zephyr/sys/printk.h"
#include <zephyr/drivers/sensor.h>
int main() {
  const struct device* hx = DEVICE_DT_GET(DT_NODELABEL(hx711));

  if (!device_is_ready(hx)) {
    printk("HX711 not ready");
    return 0;
  }

  while (1) {
    struct sensor_value val;
    int err = sensor_sample_fetch(hx);
    if (!err) {
      err = sensor_channel_get(hx, SENSOR_CHAN_VOLTAGE, &val);
    }
    printk("err=%d val=%d.%06d \n", err, val.val1, val.val2);
    k_sleep(K_SECONDS(1));
  }
}
