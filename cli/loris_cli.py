#!/usr/bin/env python3

from datetime import datetime
from pprint import pprint
import socket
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


def socket_path():
    return os.getenv("LORIS_SOCKET", "/tmp/loris.socket")


# HTTP adapter for sockets
class LorisConnection(HTTPConnection):
    def __init__(self):
        super().__init__("localhost")

    def connect(self):
        self.sock = socket.socket(socket.AF_UNIX, socket.SOCK_STREAM)
        self.sock.connect(socket_path())


class LorisConnectionPool(HTTPConnectionPool):
    def __init__(self):
        super().__init__("localhost")

    def _new_conn(self):
        return LorisConnection()


class LorisAdapter(HTTPAdapter):
    def get_connection_with_tls_context(self, request, verify, proxies=None, cert=None):
        return LorisConnectionPool()

    def get_connection(self, url, proxies=None):
        return LorisConnectionPool()


session = requests.Session()
session.mount("http://loris/", LorisAdapter())


# Utils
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

    with open("saved.yaml", "w") as f:
        yaml.safe_dump(yaml_object, f, sort_keys=False)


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


# CLI
parser = argparse.ArgumentParser(
    prog="loris",
    description="Use this tool to communicate with the running loris client.",
)

base_url = "http://loris/api"


def accept(args):
    headers = {"Accept": "application/json"}
    if args.by_eui:
        request_url = f"{base_url}/devices/by-eui/{args.device}/accept"
    else:
        request_url = f"{base_url}/devices/by-name/{args.device}/accept"

    try:
        r = session.post(request_url, headers=headers)
        if not r.ok:
            print(f"Request failed with status code {r.status_code}.", file=sys.stderr)
            try:
                details = r.json().get("detail")
            except ValueError as e:
                print(f"Failed to parse error as JSON: {e}", file=sys.stderr)
                sys.exit(1)

            if details != None:
                print(
                    f"{details}",
                    file=sys.stderr,
                )
            sys.exit(1)
    except requests.RequestException as e:
        print(f"Request failed with exception: {e}", file=sys.stderr)
        sys.exit(1)

    print(f"Device {args.device} accepted successfully!")

    try:
        payload = r.json()
    except ValueError as e:
        print(f"Failed to parse response as JSON: {e}", file=sys.stderr)
        sys.exit(1)

    try:
        yaml_string = yaml.safe_dump(payload)
        device = yaml.safe_load(yaml_string)
    except yaml.YAMLError as e:
        print(f"Failed to convert response JSON via YAML: {e}", file=sys.stderr)
        sys.exit(1)
    print()
    print_device(device, args.long)


def disconnect(args):
    headers = {"Accept": "application/json"}
    params = ""
    if args.by_eui:
        request_url = f"{base_url}/devices/by-eui/{args.device}/disconnect"
    else:
        request_url = f"{base_url}/devices/by-name/{args.device}/disconnect"

    if args.force:
        params = "force=true"

    try:
        r = session.post(request_url, params=params, headers=headers)
        if not r.ok:
            print(f"Request failed with status code {r.status_code}.", file=sys.stderr)
            try:
                details = r.json().get("detail")
            except ValueError as e:
                print(f"Failed to parse error as JSON: {e}", file=sys.stderr)
                sys.exit(1)

            if details != None:
                print(
                    f"{details}",
                    file=sys.stderr,
                )
            sys.exit(1)
    except requests.RequestException as e:
        print(f"Request failed with exception: {e}", file=sys.stderr)
        sys.exit(1)

    print(f"Device {args.device} disconnected.")

    try:
        payload = r.json()
    except ValueError as e:
        print(f"Failed to parse response as JSON: {e}", file=sys.stderr)
        sys.exit(1)

    try:
        yaml_string = yaml.safe_dump(payload)
        device = yaml.safe_load(yaml_string)
    except yaml.YAMLError as e:
        print(f"Failed to convert response JSON via YAML: {e}", file=sys.stderr)
        sys.exit(1)

    if not isinstance(device, dict) or not device:
        return

    print()
    print_device(device, args.long)


def ignore(args):
    headers = {"Accept": "application/json"}
    params = ""
    if args.by_eui:
        if args.revert:
            request_url = f"{base_url}/devices/by-eui/{args.device}/ignore"
            params = "revert=true"
        else:
            request_url = f"{base_url}/devices/by-eui/{args.device}/ignore"
    else:
        if args.revert:
            request_url = f"{base_url}/devices/by-name/{args.device}/ignore"
            params = "revert=true"
        else:
            request_url = f"{base_url}/devices/by-name/{args.device}/ignore"

    try:
        r = session.post(request_url, params=params, headers=headers)
        if not r.ok:
            print(f"Request failed with status code {r.status_code}.", file=sys.stderr)
            try:
                details = r.json().get("detail")
            except ValueError as e:
                print(f"Failed to parse error as JSON: {e}", file=sys.stderr)
                sys.exit(1)

            if details != None:
                print(
                    f"{details}",
                    file=sys.stderr,
                )
            sys.exit(1)
    except requests.RequestException as e:
        print(f"Request failed with exception: {e}", file=sys.stderr)
        sys.exit(1)

    if args.revert:
        print(f"Device {args.device} is no longer being ignored")
    else:
        print(f"Device {args.device} ignored")

    try:
        payload = r.json()
    except ValueError as e:
        print(f"Failed to parse response as JSON: {e}", file=sys.stderr)
        sys.exit(1)

    try:
        yaml_string = yaml.safe_dump(payload)
        device = yaml.safe_load(yaml_string)
    except yaml.YAMLError as e:
        print(f"Failed to convert response JSON via YAML: {e}", file=sys.stderr)
        sys.exit(1)

    print()
    print_device(device, args.long)


def list_devices(args):
    headers = {"Accept": "application/json"}

    request_url = f"{base_url}/devices"
    params = {"status": []}
    if args.pending:
        params["status"].append("pending")
    elif args.active:
        params["status"].append("active")
    elif args.ignored:
        params["status"].append("ignored")
    elif args.disconnected:
        params["status"].append("disconnected")

    try:
        r = session.get(request_url, headers=headers, params=params)
        if not r.ok:
            print(f"Request failed with status code {r.status_code}.", file=sys.stderr)
            try:
                details = r.json().get("detail")
            except ValueError as e:
                print(f"Failed to parse error as JSON: {e}", file=sys.stderr)
                sys.exit(1)

            if details != None:
                print(
                    f"{details}",
                    file=sys.stderr,
                )
            sys.exit(1)
    except requests.RequestException as e:
        print(f"Request failed with exception: {e}", file=sys.stderr)
        sys.exit(1)

    print()
    print(40 * "=")
    print("Devices".rjust(23))
    print(40 * "=", "\n")

    try:
        payload = r.json()
    except ValueError as e:
        print(f"Failed to parse response as JSON: {e}", file=sys.stderr)
        sys.exit(1)

    try:
        yaml_string = yaml.safe_dump(payload)
        yaml_dict = yaml.safe_load(yaml_string)
    except yaml.YAMLError as e:
        print(f"Failed to convert response JSON via YAML: {e}", file=sys.stderr)
        sys.exit(1)

    for device in yaml_dict:
        print_device(device, args.long)
        print()


def device(args):
    headers = {"Accept": "application/json"}

    if args.by_eui:
        request_url = f"{base_url}/devices/by-eui/{args.device}"
    else:
        request_url = f"{base_url}/devices/by-name/{args.device}"

    try:
        r = session.get(request_url, headers=headers)
        if not r.ok:
            print(f"Request failed with status code {r.status_code}.", file=sys.stderr)
            try:
                details = r.json().get("detail")
            except ValueError as e:
                print(f"Failed to parse error as JSON: {e}", file=sys.stderr)
                sys.exit(1)

            if details != None:
                print(
                    f"{details}",
                    file=sys.stderr,
                )
            sys.exit(1)
    except requests.RequestException as e:
        print(f"Request failed with exception: {e}", file=sys.stderr)
        sys.exit(1)

    try:
        payload = r.json()
    except ValueError as e:
        print(f"Failed to parse response as JSON: {e}", file=sys.stderr)
        sys.exit(1)

    try:
        yaml_string = yaml.safe_dump(payload)
        device = yaml.safe_load(yaml_string)
    except yaml.YAMLError as e:
        print(f"Failed to convert response JSON via YAML: {e}", file=sys.stderr)
        sys.exit(1)

    print_device(device, args.long)
    print()


def rename_device(args):
    headers = {"Accept": "application/json", "Content-Type": "application/json"}
    if args.by_eui:
        request_url = f"{base_url}/devices/by-eui/{args.device}"
    else:
        request_url = f"{base_url}/devices/by-name/{args.device}"

    try:
        r = session.patch(
            request_url,
            headers=headers,
            json={"newFriendlyName": args.new_friendly_name},
        )
        if not r.ok:
            print(f"Request failed with status code {r.status_code}.", file=sys.stderr)
            try:
                details = r.json().get("detail")
            except ValueError as e:
                print(f"Failed to parse error as JSON: {e}", file=sys.stderr)
                sys.exit(1)

            if details != None:
                print(
                    f"{details}",
                    file=sys.stderr,
                )
            sys.exit(1)
    except requests.RequestException as e:
        print(f"Request failed with exception: {e}", file=sys.stderr)
        sys.exit(1)

    try:
        payload = r.json()
    except ValueError as e:
        print(f"Failed to parse response as JSON: {e}", file=sys.stderr)
        sys.exit(1)

    try:
        yaml_string = yaml.safe_dump(payload)
        device = yaml.safe_load(yaml_string)
    except yaml.YAMLError as e:
        print(f"Failed to convert response JSON via YAML: {e}", file=sys.stderr)
        sys.exit(1)

    print_device(device, args.long)
    print()


def replace_device(args):
    headers = {"Accept": "application/json", "Content-Type": "application/json"}
    if args.by_eui:
        request_url = f"{base_url}/devices/by-eui/{args.old_device}/replace"
    else:
        request_url = f"{base_url}/devices/by-name/{args.old_device}/replace"

    try:
        r = session.post(
            request_url,
            headers=headers,
            data={
                "newFriendlyName": args.new_device,
                "readingsBehaviour": "discard" if args.discard else "overlap",
            },
        )
        if not r.ok:
            print(f"Request failed with status code {r.status_code}.", file=sys.stderr)
            try:
                details = r.json().get("detail")
            except ValueError as e:
                print(f"Failed to parse error as JSON: {e}", file=sys.stderr)
                sys.exit(1)

            if details != None:
                print(
                    f"{details}",
                    file=sys.stderr,
                )
            sys.exit(1)
    except requests.RequestException as e:
        print(f"Request failed with exception: {e}", file=sys.stderr)
        sys.exit(1)

    try:
        payload = r.json()
    except ValueError as e:
        print(f"Failed to parse response as JSON: {e}", file=sys.stderr)
        sys.exit(1)

    try:
        yaml_string = yaml.safe_dump(payload)
        device = yaml.safe_load(yaml_string)
    except yaml.YAMLError as e:
        print(f"Failed to convert response JSON via YAML: {e}", file=sys.stderr)
        sys.exit(1)

    print_device(device, args.long)
    print()


def remove_device(args):
    headers = {"Accept": "application/json"}
    params = ""
    if args.by_eui:
        request_url = f"{base_url}/devices/by-eui/{args.device}"
    else:
        request_url = f"{base_url}/devices/by-name/{args.device}"

    if args.force:
        params = "force=true"

    try:
        r = session.delete(request_url, headers=headers, params=params)
        if not r.ok:
            print(f"Request failed with status code {r.status_code}.", file=sys.stderr)
            try:
                details = r.json().get("detail")
            except ValueError as e:
                print(f"Failed to parse error as JSON: {e}", file=sys.stderr)
                sys.exit(1)

            if details != None:
                print(
                    f"{details}",
                    file=sys.stderr,
                )
            sys.exit(1)
    except requests.RequestException as e:
        print(f"Request failed with exception: {e}", file=sys.stderr)
        sys.exit(1)

    if not r.content.strip():
        print(f"Device {args.device} removed.")
        return

    try:
        payload = r.json()
    except ValueError as e:
        print(f"Failed to parse response as JSON: {e}", file=sys.stderr)
        sys.exit(1)

    try:
        yaml_string = yaml.safe_dump(payload)
        device = yaml.safe_load(yaml_string)
    except yaml.YAMLError as e:
        print(f"Failed to convert response JSON via YAML: {e}", file=sys.stderr)
        sys.exit(1)

    if not isinstance(device, dict) or not device:
        return

    print_device(device, args.long)
    print()


def invoke_device(args):
    headers = {"Accept": "application/json", "Content-Type": "application/json"}

    # Find the FunctionId
    if args.by_eui:
        request_url = f"{base_url}/devices/by-eui/{args.device}"
    else:
        request_url = f"{base_url}/devices/by-name/{args.device}"

    try:
        r = session.get(request_url, headers=headers)
        if not r.ok:
            print(f"Request failed with status code {r.status_code}.", file=sys.stderr)
            try:
                details = r.json().get("detail")
            except ValueError as e:
                print(f"Failed to parse error as JSON: {e}", file=sys.stderr)
                sys.exit(1)

            if details != None:
                print(
                    f"{details}",
                    file=sys.stderr,
                )
            sys.exit(1)
    except requests.RequestException as e:
        print(f"Request failed with exception: {e}", file=sys.stderr)
        sys.exit(1)

    try:
        payload = r.json()
    except ValueError as e:
        print(f"Failed to parse response as JSON: {e}", file=sys.stderr)
        sys.exit(1)

    try:
        yaml_string = yaml.safe_dump(payload)
        device = yaml.safe_load(yaml_string)
    except yaml.YAMLError as e:
        print(f"Failed to convert response JSON via YAML: {e}", file=sys.stderr)
        sys.exit(1)

    function_id = ""
    arg_type = None

    for function in device["functions"]:
        if args.identifier:
            if function.get("deviceFunctionId") == args.function:
                function_id = function.get("functionId")
                arg_type = function.get("argType")
                break
        else:
            if function.get("name") == args.function:
                function_id = function.get("functionId")
                arg_type = function.get("argType")
                break

    # Invoke the FunctionId
    request_url = f"{base_url}/functions/{function_id}/invoke"

    def get_bool(input):
        input.lowercase()
        if input == "1" or input.lowercase() == "true":
            return True
        elif input == "0" or input.lowercase() == "false":
            return False
        raise ValueError(f"not a bool: {input}")

    payload = None
    if args.arg:
        try:
            match arg_type:
                case "int":
                    payload = {"arg": int(args.arg)}
                case "float":
                    payload = {"arg": float(args.arg)}
                case "bool":
                    payload = {"arg": get_bool(args.arg)}
                case "string":
                    payload = {"arg": args.arg}
                case _:
                    payload = None
        except ValueError:
            print(
                f"Wrong value as argument, type should be {arg_type} and the arg is {args.arg}"
            )
            sys.exit(1)

    try:
        r = session.post(request_url, headers=headers, json=payload)

        if not r.ok:
            print(f"Request failed with status code {r.status_code}.", file=sys.stderr)
            try:
                details = r.json().get("detail")
            except ValueError as e:
                print(f"Failed to parse error as JSON: {e}", file=sys.stderr)
                sys.exit(1)

            if details != None:
                print(
                    f"{details}",
                    file=sys.stderr,
                )
            sys.exit(1)
    except requests.RequestException as e:
        print(f"Request failed with exception: {e}", file=sys.stderr)
        sys.exit(1)

    print(f"Function {args.function} called successfully!")


def apply(args):
    headers = {"Accept": "application/json", "Content-Type": "application/json"}
    request_url = f"{base_url}/automations/apply"

    try:
        with open(args.filepath, "r") as yaml_in:
            yaml_object = yaml.safe_load(yaml_in)
            convert_yaml(yaml_object)
    except yaml.YAMLError as e:
        print(f"Invalid YAML syntax in {args.filepath}: {e}", file=sys.stderr)
        sys.exit(1)

    # Useful for debugging
    #
    # with open("saved.json", "w") as f:
    #    json.dump(yaml_object, f, indent=2, default=dict)

    try:
        json_string = json.dumps(yaml_object, default=str)
    except (TypeError, ValueError) as e:
        print(f"Failed to convert YAML object to JSON: {e}", file=sys.stderr)
        sys.exit(1)

    try:
        r = session.post(request_url, data=json_string, headers=headers)
        if not r.ok:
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
    except requests.RequestException as e:
        print(f"Post fequest failed with exception: {e}", file=sys.stderr)
        sys.exit(1)

    print("Automation applied successfully!")


def validate(args):
    headers = {"Accept": "application/json", "Content-Type": "application/json"}
    request_url = f"{base_url}/automations/validate"

    try:
        with open(args.filepath, "r") as yaml_in:
            yaml_object = yaml.safe_load(yaml_in)
            convert_yaml(yaml_object)
    except yaml.YAMLError as e:
        print(f"Invalid YAML syntax in {args.filepath}: {e}", file=sys.stderr)
        sys.exit(1)

    # Useful for debugging
    #
    # with open("saved.json", "w") as f:
    #    json.dump(yaml_object, f, indent=2, default=dict)

    try:
        json_string = json.dumps(yaml_object, default=str)
    except (TypeError, ValueError) as e:
        print(f"Failed to convert YAML object to JSON: {e}", file=sys.stderr)
        sys.exit(1)

    try:
        r = session.post(request_url, data=json_string, headers=headers)
        if not r.ok:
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
    except requests.RequestException as e:
        print(f"Post fequest failed with exception: {e}", file=sys.stderr)
        sys.exit(1)

    print("Validation was successful!")


def list_automations():
    headers = {"Accept": "application/json"}

    request_url = f"{base_url}/automations"

    try:
        r = session.get(request_url, headers=headers)
        if not r.ok:
            print(f"Request failed with status code {r.status_code}.", file=sys.stderr)
            try:
                details = r.json().get("detail")
            except ValueError as e:
                print(f"Failed to parse error as JSON: {e}", file=sys.stderr)
                sys.exit(1)

            if details != None:
                print(
                    f"{details}",
                    file=sys.stderr,
                )
            sys.exit(1)
    except requests.RequestException as e:
        print(f"Request failed with exception: {e}", file=sys.stderr)
        sys.exit(1)

    print()
    print(40 * "=")
    print("Automations".rjust(23))
    print(40 * "=", "\n")

    try:
        payload = r.json()
    except ValueError as e:
        print(f"Failed to parse response as JSON: {e}", file=sys.stderr)
        sys.exit(1)

    try:
        yaml_string = yaml.safe_dump(payload)
        yaml_dict = yaml.safe_load(yaml_string)
    except yaml.YAMLError as e:
        print(f"Failed to convert response JSON via YAML: {e}", file=sys.stderr)
        sys.exit(1)

    pprint(yaml_dict)


def users(args):
    pass


subparsers = parser.add_subparsers(help="Subcommand help")

# =========
#  Devices
# =========
device_subparser = subparsers.add_parser("device", help="Device submenu")
device_subparser.set_defaults(func=lambda _args: device_subparser.print_help())

device_subparsers = device_subparser.add_subparsers(help="Device actions")

# Accept: `loris device accept [-l] [-d] <device>`
accept_subparser = device_subparsers.add_parser("accept", help="Accept the device")
accept_subparser.add_argument(
    "device",
    type=str,
    help="Friendly name (default) or the EUI (-d option) of the device",
)
accept_subparser.add_argument(
    "-d", "--by-eui", help="Select the device by EUI", action="store_true"
)
accept_subparser.add_argument(
    "-l", "--long", help="Use a long listing format", action="store_true"
)
accept_subparser.set_defaults(func=accept)

# Disconnect: `loris device disconnect [-l] [-d] [-f] <device>`
disconnect_subparser = device_subparsers.add_parser(
    "disconnect", help="Disconnect the device"
)
disconnect_subparser.add_argument(
    "device",
    type=str,
    help="Friendly name (default) or the EUI (-d option) of the device",
)
disconnect_subparser.add_argument(
    "-d", "--by-eui", help="Select the device by EUI", action="store_true"
)
disconnect_subparser.add_argument(
    "-f", "--force", help="Force disconnect", action="store_true"
)
disconnect_subparser.add_argument(
    "-l", "--long", help="Use a long listing format", action="store_true"
)
disconnect_subparser.set_defaults(func=disconnect)

# Ignore: `loris device ignore [-l] [-d] [-r] <device>`
ignore_subparser = device_subparsers.add_parser("ignore", help="Ignore the device")
ignore_subparser.add_argument(
    "-d", "--by-eui", help="Select the device by EUI", action="store_true"
)
ignore_subparser.add_argument(
    "-r", "--revert", help="Revert the ignore", action="store_true"
)
ignore_subparser.add_argument(
    "device",
    type=str,
    help="Friendly name (default) or the EUI (-d option) of the device",
)
ignore_subparser.add_argument(
    "-l", "--long", help="Use a long listing format", action="store_true"
)
ignore_subparser.set_defaults(func=ignore)


# Get: `loris device get [-l] [-d] <device>`
get_device_subparser = device_subparsers.add_parser(
    "info", help="Show information about the device"
)
get_device_subparser.add_argument(
    "-l", "--long", help="Use a long listing format", action="store_true"
)
get_device_subparser.add_argument(
    "-d", "--by-eui", action="store_true", help="Select the device by EUI"
)
get_device_subparser.add_argument(
    "device", type=str, help="Friendly name (default) or EUI (-d) of the device"
)
get_device_subparser.set_defaults(func=device)

# Rename: `loris device rename [-l] [-d] <device> <new_friendly_name>`
rename_device_subparser = device_subparsers.add_parser(
    "rename", help="Rename the device (changes the friendlyName)"
)
rename_device_subparser.add_argument(
    "-l", "--long", help="Use a long listing format", action="store_true"
)
rename_device_subparser.add_argument(
    "-d", "--by-eui", action="store_true", help="Select the device by EUI"
)
rename_device_subparser.add_argument(
    "device", type=str, help="Friendly name (default) or EUI (-d) of the device"
)
rename_device_subparser.add_argument(
    "new_friendly_name", type=str, help="New friendly name to replace the old one"
)
rename_device_subparser.set_defaults(func=rename_device)

# Replace: `loris device replace [-l] [-d] [-x] <old_device> <new_device>`
replace_device_subparser = device_subparsers.add_parser(
    "replace", help="Replace the device (requires the same capabilities)"
)
replace_device_subparser.add_argument(
    "-l", "--long", help="Use a long listing format", action="store_true"
)
replace_device_subparser.add_argument(
    "-d", "--by-eui", action="store_true", help="Select the device by EUI"
)
replace_device_subparser.add_argument(
    "old_device", type=str, help="Friendly name (default) or EUI (-d) of the old device"
)
replace_device_subparser.add_argument(
    "new_device", type=str, help="Friendly name (default) or EUI (-d) of the new device"
)
replace_device_subparser.add_argument(
    "-x",
    "--discard",
    action="store_true",
    help="Discard sensor readings from the replaced device",
)
replace_device_subparser.set_defaults(func=replace_device)

# Remove: `loris device remove [-f] [-d] [-l] <device>`
remove_device_subparser = device_subparsers.add_parser(
    "remove", help="Remove the device"
)
remove_device_subparser.add_argument(
    "-f", "--force", help="Force remove", action="store_true"
)
remove_device_subparser.add_argument(
    "-l", "--long", help="Use a long listing format", action="store_true"
)
remove_device_subparser.add_argument(
    "-d", "--by-eui", action="store_true", help="Select the device by EUI"
)
remove_device_subparser.add_argument(
    "device", type=str, help="Friendly name (default) or EUI (-d) of the device"
)
remove_device_subparser.set_defaults(func=remove_device)

# Invoke: `loris device invoke [-d] [-i] <device> <function> [-a arg]`
invoke_device_subparser = device_subparsers.add_parser(
    "invoke", help="Invoke the device function"
)
invoke_device_subparser.add_argument("device", help="Device name or EUI")
invoke_device_subparser.add_argument("function", help="Function name to invoke")
invoke_device_subparser.add_argument(
    "-d", "--by-eui", action="store_true", help="Select the device by EUI"
)
invoke_device_subparser.add_argument(
    "-n",
    "--identifier",
    action="store_true",
    help="Find the function by it's ID assigned to the device",
)
invoke_device_subparser.add_argument(
    "-a",
    "--arg",
    type=str,
    default=None,
    help="Pass the argument",
)
invoke_device_subparser.set_defaults(func=invoke_device)

# =======
#  Lists
# =======

# Devices: `loris devices [-l] [-p] [-a] [-i] [-d]`
devices_subparser = subparsers.add_parser("devices", help="List devices")
devices_subparser.add_argument(
    "-l", "--long", help="Verbose output", action="store_true"
)
devices_subparser.add_argument(
    "-p", "--pending", help="List pending devices", action="store_true"
)
devices_subparser.add_argument(
    "-a", "--active", help="List active devices", action="store_true"
)
devices_subparser.add_argument(
    "-i", "--ignored", help="List ignored devices", action="store_true"
)
devices_subparser.add_argument(
    "-d", "--disconnected", help="List disconnected devices", action="store_true"
)
devices_subparser.set_defaults(func=list_devices)

# Automations: `loris automations`
automations_subparser = subparsers.add_parser("automations", help="List automations")
devices_subparser.set_defaults(func=list_devices)

# ====================
#  Manage automations
# ====================

# Validate: `loris validate <filepath>
validate_subparser = subparsers.add_parser(
    "validate", help="Validate the automation file"
)
validate_subparser.add_argument(
    "filepath", type=str, help="Path to the automation file"
)
validate_subparser.set_defaults(func=validate)

# Apply: `loris apply <filepath>
apply_subparser = subparsers.add_parser("apply", help="Apply the automation file")
apply_subparser.add_argument("filepath", type=str, help="Path to the automation file")
apply_subparser.set_defaults(func=apply)


# Users
users_subparser = subparsers.add_parser("users", help="Users submenu")


def main():
    args = parser.parse_args()
    if "func" not in args:
        parser.print_help()
        return
    try:
        args.func(args)
    except requests.exceptions.ConnectionError:
        print(
            f"Could not connect to the loris client at {socket_path()}. "
            "Is it running? Set LORIS_SOCKET to use a different socket.",
            file=sys.stderr,
        )
        sys.exit(1)
    except Exception as e:
        print(e, file=sys.stderr)
        sys.exit(1)


if __name__ == "__main__":
    main()
