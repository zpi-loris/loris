/*
 * Copyright (c) 2026 Jan Kubów
 *
 * SPDX-License-Identifier: MIT
 */

#include "loris/utils.h"
#include "loris/models/capabilities.h"
#include "loris/models/sensor.h"
#include "loris/result.h"

result_t get_function(function_t** out, capabilities_t* capabilities, int idx) {
  int i = 0;
  SYS_SLIST_FOR_EACH_CONTAINER(&capabilities->functions, *out, node) {
    if (i == idx) {
      return OK;
    }
    i++;
  }
  return ERROR;
}

result_t get_sensor(sensor_t** out, capabilities_t* capabilities, int idx) {
  int i = 0;
  SYS_SLIST_FOR_EACH_CONTAINER(&capabilities->sensors, *out, node) {
    if (i == idx) {
      return OK;
    }
    i++;
  }
  return ERROR;
}
