/*
 * Copyright (c) 2026 Jan Kubów
 *
 * SPDX-License-Identifier: MIT
 */

#ifndef LORIS_UTILS_H
#define LORIS_UTILS_H

#include "loris/models/capabilities.h"
#include "loris/models/function.h"
#include "loris/models/sensor.h"

/*
 * @brief Get the function at specified index
 *
 * @param out Pointer to a pointer of function_t
 * @param capabilities Capabilities of the device
 * @param idx Index at which the function is located
 *
 * @retval OK Function found
 * @retval ERROR Function not found
 */
result_t get_function(function_t** out, capabilities_t* capabilities, int idx);
/*
 * @brief Get the sensor at specified index
 *
 * @param out Pointer to a pointer of sensor_t
 * @param capabilities Capabilities of the device
 * @param idx Index at which the sensor is located
 *
 * @retval OK Sensor found
 * @retval ERROR Sensor not found
 */
result_t get_sensor(sensor_t** out, capabilities_t* capabilities, int idx);

#endif
