# loris

Automation and monitoring platform with Web GUI and CLI working with zephyr
based devices using custom _loris_ protobuf protocol.

- Ready to use device designs including **plant monitoring**, **irigiation** and
  **feeder systems**
- Zephyr based **framework to build custom devices** with full loris
  compatibility and out of the box LoRaWAN integration.
- Complete **IoT platform optimised for timeseries data aggregation with custom
  automation engine** system taking use of device's sensors data and time
  changes.
  - Invoke an actuation function on a device
  - Call http endpoints for custom integrations
- **Web GUI** for managing devices, sensors monitoring and automation rules
  management with role based access so you can share your system with others not
  worrying about breaking your configuration
- **CLI** for local and ssh based configuration and device's management **using
  Unix Sockets for IPC communication**. Validate, apply and view automations as
  simple files on your file system with full source control capabilities.

**Overview**

```bash

.
├── app                   # IoT server platform
├── chirpstack_simulator  # fork module with loris protocol integrated
├── cli
├── docs                  # documentation module
├── images                # docker and compoose files for infrustructure
├── protocol              # protobuf protocol definition
├── schematics            # designed devices schematics
├── scripts               # infrustructure scripts
├── web_gui
└── zephyr                # framework project and ready to use implementations
    ├── applications      # sample devices applications
    └── modules/libloris  # main framework module
```

## Automations

Automations consist of three main sections: **Triggers**, **Conditions**, and
**Actions**.

### Triggers

Triggers are a starting point of an automation. They define an **event** that
should trigger the automation. Each one from the list is treated separately and
can invoke the automation in the same way.

#### Sensor

Triggers an automation based on state or value changes reported by a device
sensor.

##### Common Parameters

These parameters apply to all sensor trigger configurations:

| Parameter | Type     | Required | Default | Description                                                 |
| :-------- | :------- | :------: | :-----: | :---------------------------------------------------------- |
| `device`  | `string` |   Yes    |    —    | Friendly name of the target device (e.g., `"Living Room"`). |
| `sensor`  | `string` |   Yes    |    —    | Identifier of the sensor entity (e.g., `env_temp_sensor`).  |

---

##### On new value with limit (`above` / `below`)

Triggers when the sensor value enters a defined range. You can use `above`
alone, `below` alone, or combine both to create a bounded interval.

| Parameter | Type      | Required | Default | Description                                                                    |
| :-------- | :-------- | :------: | :-----: | :----------------------------------------------------------------------------- |
| `above`   | `number`  |   No*    |    —    | Triggers when the new value is strictly greater than this threshold.           |
| `below`   | `number`  |   No*    |    —    | Triggers when the new value is strictly less than this threshold.              |
| `changed` | `boolean` |    No    | `false` | If `true`, triggers only when the new value differs from the previous reading. |

_\*At least one of `above` or `below` must be specified in this mode._

```yaml
triggers:
  - sensor:
      device: "Living Room"
      sensor: env_temp_sensor
      above: 25
      below: 30
      changed: true
```

##### On crossed (`crossed`)

Triggers at the exact moment a sensor value crosses a specific boundary. Cannot
be combined with `above` or `below`.

| Parameter    | Type      | Required | Default | Description                                                                                                                |
| :----------- | :-------- | :------: | :-----: | :------------------------------------------------------------------------------------------------------------------------- |
| `crossed`    | `number`  |   Yes    |    —    | The boundary value that must be crossed to fire the trigger.                                                               |
| `top-bottom` | `boolean` |    No    | `false` | Direction of crossing. `true` triggers when falling from above to below; `false` triggers when rising from below to above. |

```yaml
triggers:
  - sensor:
      device: "Living Room"
      sensor: env_temp_sensor
      crossed: 30
      top-bottom: true
```

##### New value

Triggers when the sensor sends a new value. For this there just need to be
`device` and `sensor` defined.

| Parameter | Type      | Required | Default | Description                                                                    |
| :-------- | :-------- | :------: | :-----: | :----------------------------------------------------------------------------- |
| `changed` | `boolean` |    No    | `false` | If `true`, triggers only when the new value differs from the previous reading. |

```yaml
triggers:
  - sensor:
      device: "Living Room"
      sensor: env_temp_sensor
      changed: true
```

#### Time

Triggers an automation at a specific time of day. You can define the schedule
using either a single time string or an explicit hour/minute object.

##### Common Parameters

| Parameter | Type                 | Required | Description                                                                                                                                       |
| :-------- | :------------------- | :------: | :------------------------------------------------------------------------------------------------------------------------------------------------ |
| `time`    | `string` \| `object` |   Yes    | The target invocation time, formatted either as an `"HH:MM"` string or an object containing `hour` and `minute` (minute defaults to 0 if omited). |

---

**Format 1**:

```yaml
triggers:
  - time:
      time: "12:00"
```

**Format 2**:

```yaml
triggers:
  - time:
      time:
        hour: 12
        minute: 0
```

### Conditions

Conditions act as optional gates checked after a trigger fires. All defined
conditions must evaluate to `true` for the automation's actions to execute.

---

#### Sensor

Checks the current value or state of a device sensor before proceeding.

##### Common Parameters

These parameters apply to all sensor condition configurations:

| Parameter | Type     | Required | Default | Description                                                 |
| :-------- | :------- | :------: | :-----: | :---------------------------------------------------------- |
| `device`  | `string` |   Yes    |    —    | Friendly name of the target device (e.g., `"Living Room"`). |
| `sensor`  | `string` |   Yes    |    —    | Identifier of the sensor entity (e.g., `env_temp_sensor`).  |

---

##### Exact match (`is`)

Evaluates whether a sensor's current state strictly equals a specific value.

| Parameter | Type                              | Required | Description                                                     |
| :-------- | :-------------------------------- | :------: | :-------------------------------------------------------------- |
| `is`      | `boolean` \| `number` \| `string` |   Yes    | Passes if the current sensor value strictly matches this value. |

```yaml
conditions:
  - sensor:
      device: "Front Door"
      sensor: closed_sensor
      is: true
```

##### Exclusion (`not`)

Evaluates whether a sensor's current state differs from a specific value.

| Parameter | Type                              | Required | Description                                                   |
| :-------- | :-------------------------------- | :------: | :------------------------------------------------------------ |
| `not`     | `boolean` \| `number` \| `string` |   Yes    | Passes if the current sensor value does not equal this value. |

```yaml
conditions:
  - sensor:
      device: "Front Door"
      sensor: closed_sensor
      not: false
```

##### Limit / Range (`above` / `below`)

Evaluates whether a numeric sensor value falls within a specified range. You can
use `above` alone, `below` alone, or combine both to create a bounded interval.

| Parameter | Type     | Required | Description                                                          |
| :-------- | :------- | :------: | :------------------------------------------------------------------- |
| `above`   | `number` |   No*    | Passes if the current value is strictly greater than this threshold. |
| `below`   | `number` |   No*    | Passes if the current value is strictly less than this threshold.    |

_\*At least one of `above` or `below` must be specified in this mode._

```yaml
conditions:
  - sensor:
      device: "Living Room"
      sensor: env_temp_sensor
      above: 18
      below: 24
```

---

#### Time

Checks whether the current time falls within a specified time window. Both
`after` and `before` accept either a `"HH:MM"` string or a structured `Hour` /
`Minute` object.

##### Parameters

| Parameter | Type                 | Required | Description                                                                            |
| :-------- | :------------------- | :------: | :------------------------------------------------------------------------------------- |
| `after`   | `string` \| `object` |   No*    | Passes if the current time is after this timestamp (`"HH:MM"` or `{ hour, minute }`).  |
| `before`  | `string` \| `object` |   No*    | Passes if the current time is before this timestamp (`"HH:MM"` or `{ hour, minute }`). |

_\*At least one of `after` or `before` must be specified._

> **Overnight Windows:** When `before` is earlier than `after` (for example,
> `after: "22:00"` and `before: "06:00"`), the window automatically spans across
> midnight into the next day.

##### Examples

**Same-day time window (using string format)**:

```yaml
conditions:
  - time:
      after: "08:00"
      before: "17:30"
```

**Overnight window across midnight (using object format)**:

```yaml
conditions:
  - time:
      after:
        hour: 22
      before:
        hour: 6
        minute: 30
```

### Actions

Actions define the tasks executed when a trigger fires and all conditions pass.
Actions run sequentially in the order they are listed.

#### Device Call (`device-call`)

Invokes an actuation function exposed by a target device's capabilities.

##### Parameters

| Parameter    | Type                              | Required | Description                                                                                                |
| :----------- | :-------------------------------- | :------: | :--------------------------------------------------------------------------------------------------------- |
| `device`     | `string`                          |   Yes    | Friendly name of the target device (e.g., `"Living Room Light"`).                                          |
| `function`   | `string`                          |   Yes    | Name of the actuation function exposed by the device capabilities (e.g., `set_power`, `set_brightness`).   |
| `value`      | `boolean` \| `number` \| `string` |    No    | Optional argument passed to the function (e.g., `true`, `75`, or `"warm"`).                                |
| `wake-after` | `integer`                         |    No    | Optionaly defines a interval after which the device should wake up again for another downlink (in seconds) |

##### Examples

**Setting a boolean state (turning a device on)**

```yaml
actions:
  - device-call:
      device: "Living Room Light"
      function: set_power
      value: true
```

**Setting a numeric level with a wake-after**

```yaml
actions:
  - device-call:
      device: "Bedroom Blinds"
      function: set_position
      value: 50
      wake-after: 10
```

**Triggering a parameterless function**

```yaml
actions:
  - device-call:
      device: "Coffee Maker"
      function: start_brew
```

#### Http Request (http)

Sends HTTP and HTTPS requests to a web service. Most of the HTTP methods are
allowed and there can be even request headers specified. **It can be used for
example to connect some message queues or push notification service like
ntfy.sh**

##### Parameters

| Parameter | Type       | Required | Description                                                                                                                                                                                                                   |
| :-------- | :--------- | :------: | :---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `get`     | `string`   |   No*    | URL for HTTP GET method                                                                                                                                                                                                       |
| `post`    | `string`   |   No*    | URL for HTTP POST method                                                                                                                                                                                                      |
| `put`     | `string`   |   No*    | URL for HTTP PUT method                                                                                                                                                                                                       |
| `patch`   | `string`   |   No*    | URL for HTTP PATCH method                                                                                                                                                                                                     |
| `delete`  | `string`   |   No*    | URL for HTTP DELETE method                                                                                                                                                                                                    |
| `text`    | `string`   |    No    | Optional text body, encoded as UTF8 text. Body is used only in `post`, `put` and `patch` requests                                                                                                                             |
| `json`    | `string`   |    No    | Optional json body, encoded as UTF8 text. This sets application/json content type. Body is used only in `post`, `put` and `patch` requests                                                                                    |
| `headers` | `object[]` |    No    | Optionaly defines http request headers. They must be formatted as a list of objects containing `header` and `value`. Keep in mind that **only request headers are allowed** and values must contain only non ASCII characters |

_\*At least one of `get`, `post`, `put`, `patch`, `delete` must be specified._

##### Examples

**Simple GET request**

```yaml
actions:
  - http:
      get: https://example.com
```

**POST request with text body**

```yaml
actions:
  - device-call:
      post: https://ntfy.sh/my-topic
      text: |
        This is an example text body. It can be longer than anything allowed. For example i can write this all day and not get tired. You see ?
```

**POST request with body and additional headers**

```yaml
actions:
  - device-call:
      post: https://ntfy.sh/my-topic
      text: |
        This is an example text body. It can be longer than anything allowed. For example i can write this all day and not get tired. You see ?
      headers:
        - header: Title
          value: This is a TITLE my friend
        - header: Priority
          value: urgent
```
