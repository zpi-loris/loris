from requests import Response
from datetime import datetime
from pprint import pprint
from requests.adapters import HTTPAdapter
from urllib3.connectionpool import HTTPConnectionPool
from urllib3.connection import HTTPConnection
import sys
import re
import argparse
import yaml
import json
import requests
import os


def convert_yaml(yaml_object):
    for automation in yaml_object:
        for command, a_values in automation.items():
            if command in ("triggers", "conditions", "actions"):
                new_params = []
                for c_values in a_values:
                    for c_type, params in c_values.items():
                        params = {"$type": c_type, **params}
                        new_params.append(params)
                automation[command] = new_params


def print_device(device: dict, long=False):
    device_name = device.pop("friendlyName")
    max_name_len = max(1, 38)
    trimmed_name = device_name[:max_name_len]
    print(f" {trimmed_name} ".center(40, "#"))
    print()

    for key, value in device.items():
        if not long and key in ("deviceId", "lastSeen"):
            continue
        if len(value) == 0:
            continue
        if key == "lastSeen":
            value = datetime.fromisoformat("2026-11-24T22:57:47.266635Z")

        if key == "functions":
            print("Functions:")

            for i, fnc in enumerate(value, 1):
                print(f"    {i}. Name: {fnc.get('name')}")
                print(f"       Description: {fnc.get('description')}")
                print(f"       ArgType: {fnc.get('argType')}")
                if long:
                    print(f"       FunctionId: {fnc.get('functionId')}")
                    print(f"       DeviceFunctionId: {fnc.get('deviceFunctionId')}")
        elif key == "sensors":
            print("Sensors:")

            for i, sensor in enumerate(value, 1):
                print(f"    {i}. Name: {sensor.get('name')}")
                print(f"       Description: {sensor.get('description')}")
                print(f"       Semantics: {sensor.get('semantics')}")
                print(f"       Unit: {sensor.get('unit')}")
                if long:
                    print(f"       SensorId: {sensor.get('functionId')}")
                    print(f"       DeviceSensorId: {sensor.get('deviceSensorId')}")
                    print(f"       ValueType: {sensor.get('valueType')}")
        else:
            print(f"{key}: {value}")


def print_automation_errors(r: Response):
    def print_invalid_rule(invalid_rule):
        print(f"Invalid automation: {invalid_rule.get('name')}", file=sys.stderr)
        print(f"Automation ID: {invalid_rule.get('id')}", file=sys.stderr)

        errors = invalid_rule.get("errors")

        for i, err in enumerate(errors, 1):
            pointer = err.get("pointer")
            value = err.get("value")
            details = err.get("details")

            print(f"    {i}. Field:  {pointer}", file=sys.stderr)
            print(f"       Value:  '{value}'", file=sys.stderr)
            print(f"       Detail: {details}", file=sys.stderr)

    def print_syntax_error(error):
        code = list(error.keys())[1]
        print(code)
        pattern = r"\$\[(\d+)\]\.(\w+)\[(\d+)\]"

        match = re.search(pattern, code)

        if match:
            automation_idx = int(match.group(1))
            command = match.group(2).strip()
            command_idx = int(match.group(3))

            print(
                f"Syntax error in automation number {automation_idx}, in command {command}, block {command_idx}",
                file=sys.stderr,
            )

    print(f"Request failed with status code {r.status_code}.", file=sys.stderr)
    try:
        payload = r.json()
    except ValueError as e:
        print(f"Failed to parse error as JSON: {e}", file=sys.stderr)
        sys.exit(1)

    if "invalidRules" in payload:
        for invalid_rule in payload["invalidRules"]:
            print_invalid_rule(invalid_rule)
    elif "errors" in payload:
        print_syntax_error(payload["errors"])
    else:
        print(
            "Could not retrieve invalid rules nor syntax errors from the error message",
            file=sys.stderr,
        )
    sys.exit(1)


def json_automations_payload(filepath: list[str]):
    def load_automation_files():
        yaml_result = []
        for file in filepath:
            try:
                with open(file, "r") as yaml_in:
                    yaml_object = yaml.safe_load(yaml_in)
                    convert_yaml(yaml_object)
                    yaml_result += yaml_object
            except (yaml.YAMLError, TypeError) as e:
                print(f"Invalid YAML syntax in {file}: {e}", file=sys.stderr)
                sys.exit(1)
        return yaml_result

    yaml_result = load_automation_files()

    try:
        return json.dumps(yaml_result, default=str)
    except (TypeError, ValueError) as e:
        print(f"Failed to convert YAML object to JSON: {e}", file=sys.stderr)
        sys.exit(1)
