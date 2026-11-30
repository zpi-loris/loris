#!/usr/bin/env python3

from datetime import datetime
import socket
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


def print_device(device: dict, verbose=False):
    device_name = device.pop("friendlyName")
    max_name_len = max(1, 38)
    trimmed_name = device_name[:max_name_len]
    print(f" {trimmed_name} ".center(40, "#"))
    print()

    for key, value in device.items():
        if not verbose and key in ("deviceId", "lastSeen"):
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
                if verbose:
                    print(f"       FunctionId: {fnc.get('functionId')}")
                    print(f"       DeviceFunctionId: {fnc.get('deviceFunctionId')}")
        elif key == "sensors":
            print("Sensors:")

            for i, sensor in enumerate(value, 1):
                print(f"    {i}. Name: {sensor.get('name')}")
                print(f"       Description: {sensor.get('description')}")
                print(f"       Semantics: {sensor.get('semantics')}")
                print(f"       Unit: {sensor.get('unit')}")
                if verbose:
                    print(f"       SensorId: {fnc.get('functionId')}")
                    print(f"       DeviceSensorId: {fnc.get('deviceFunctionId')}")
                    print(f"       ValueType: {fnc.get('valueType')}")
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
        print(f"        Value:  '{value}'", file=sys.stderr)
        print(f"        Detail: {details}", file=sys.stderr)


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

    r = session.post(request_url, headers=headers)

    if not r.ok:
        try:
            details = r.json().get("detail")
            print(
                f"Request failed with status code {r.status_code}: {details}",
                file=sys.stderr,
            )
        except Exception as e:
            print(e, file=sys.stderr)
            print(f"Request failed with status code {r.status_code}.", file=sys.stderr)

        sys.exit(1)

    print(f"Device {args.device} accepted successfully!")
    yaml_string = yaml.safe_dump(r.json())
    device = yaml.safe_load(yaml_string)
    print()
    print_device(device, args.verbose)


def disconnect(args):
    headers = {"Accept": "application/json"}
    if args.by_eui:
        request_url = f"{base_url}/devices/by-eui/{args.device}/disconnect"
    else:
        request_url = f"{base_url}/devices/by-name/{args.device}/disconnect"

    if args.force:
        r = session.post(request_url, params="force=true", headers=headers)
    else:
        r = session.post(request_url, headers=headers)

    if not r.ok:
        try:
            details = r.json().get("detail")
            print(
                f"Request failed with status code {r.status_code}: {details}",
                file=sys.stderr,
            )
        except Exception as e:
            print(e, file=sys.stderr)
            print(f"Request failed with status code {r.status_code}.", file=sys.stderr)

        sys.exit(1)

    print(f"Device {args.device} disconnected")
    yaml_string = yaml.safe_dump(r.json())
    device = yaml.safe_load(yaml_string)
    print()
    print_device(device, args.verbose)


def ignore(args):
    headers = {"Accept": "application/json"}
    if args.by_eui:
        if args.revert:
            request_url = f"{base_url}/devices/by-eui/{args.device}/ignore"
            r = session.post(request_url, params="revert=true", headers=headers)
        else:
            request_url = f"{base_url}/devices/by-eui/{args.device}/ignore"
            r = session.post(request_url, headers=headers)
    else:
        if args.revert:
            request_url = f"{base_url}/devices/by-name/{args.device}/ignore"
            r = session.post(request_url, params="revert=true", headers=headers)
        else:
            request_url = f"{base_url}/devices/by-name/{args.device}/ignore"
            r = session.post(request_url, headers=headers)

    if not r.ok:
        try:
            details = r.json().get("detail")
            print(
                f"Request failed with status code {r.status_code}: {details}",
                file=sys.stderr,
            )
        except Exception as e:
            print(e, file=sys.stderr)
            print(f"Request failed with status code {r.status_code}.", file=sys.stderr)

        sys.exit(1)

    if args.revert:
        print(f"Device {args.device} is no longer being ignored")
    else:
        print(f"Device {args.device} ignored")
    yaml_string = yaml.safe_dump(r.json())
    device = yaml.safe_load(yaml_string)
    print()
    print_device(device, args.verbose)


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

    r = session.get(request_url, headers=headers, params=params)

    if not r.ok:
        try:
            details = r.json().get("detail")
            print(
                f"Request failed with status code {r.status_code}: {details}",
                file=sys.stderr,
            )
        except Exception as e:
            print(e, file=sys.stderr)
            print(f"Request failed with status code {r.status_code}.", file=sys.stderr)

        sys.exit(1)

    print()
    print(40 * "=")
    print("Devices".rjust(23))
    print(40 * "=", "\n")

    yaml_string = yaml.safe_dump(r.json())
    yaml_dict = yaml.safe_load(yaml_string)
    for device in yaml_dict:
        print_device(device, args.verbose)
        print()


def device(args):
    headers = {"Accept": "application/json"}

    if args.by_eui:
        request_url = f"{base_url}/devices/by-eui/{args.device}"
    else:
        request_url = f"{base_url}/devices/by-name/{args.device}"

    r = session.get(request_url, headers=headers)

    if not r.ok:
        try:
            details = r.json().get("detail")
            print(
                f"Request failed with status code {r.status_code}: {details}",
                file=sys.stderr,
            )
        except Exception as e:
            print(e, file=sys.stderr)
            print(f"Request failed with status code {r.status_code}.", file=sys.stderr)

    yaml_string = yaml.safe_dump(r.json())
    device = yaml.safe_load(yaml_string)
    print_device(device, args.verbose)
    print()

    yaml_string = yaml.safe_dump(r.json())
    pprint(yaml_string)
    """
    if args.rename:
        if args.by_eui:
            request_url = f"{base_url}/devices/by-eui/{args.device}"
        else:
            request_url = f"{base_url}/devices/by-name/{args.device}"

        r = session.patch(
            request_url,
            headers=headers,
            data={"newFriendlyName": args.new_friendly_name},
        )

        if not r.ok:
            try:
                details = r.json().get("detail")
                print(
                    f"Request failed with status code {r.status_code}: {details}",
                    file=sys.stderr,
                )
            except Exception as e:
                print(e, file=sys.stderr)
                print(
                    f"Request failed with status code {r.status_code}.", file=sys.stderr
                )
    elif args.replace:
        if args.by_eui:
            request_url = f"{base_url}/devices/by-eui/{args.device}/replace"
        else:
            request_url = f"{base_url}/devices/by-name/{args.device}/replace"

        r = session.post(
            request_url,
            headers=headers,
            data={
                "newFriendlyName": args.new_friendly_name,
                "readingsBehaviour": args.readings_behaviour,
            },
        )

        if not r.ok:
            try:
                details = r.json().get("detail")
                print(
                    f"Request failed with status code {r.status_code}: {details}",
                    file=sys.stderr,
                )
            except Exception as e:
                print(e, file=sys.stderr)
                print(
                    f"Request failed with status code {r.status_code}.", file=sys.stderr
                )
                """


def apply(args):
    headers = {"Accept": "application/json", "Content-Type": "application/json"}
    request_url = f"{base_url}/automations/apply"

    with open(args.filepath, "r") as yaml_in:
        yaml_object = yaml.safe_load(yaml_in)
        convert_yaml(yaml_object)

    # Useful for debugging
    #
    # with open("saved.json", "w") as f:
    #    json.dump(yaml_object, f, indent=2, default=dict)

    json_string = json.dumps(yaml_object, default=str)

    r = session.post(request_url, data=json_string, headers=headers)
    if not r.ok:
        try:
            print(f"Request failed with status code {r.status_code}", file=sys.stderr)
            data = r.json()

            if "invalidRules" in data:
                for invalid_rule in data["invalidRules"]:
                    print_invalid_rule(invalid_rule)
            elif "errors" in data:
                print_syntax_error(data["errors"])
        except Exception as e:
            print(e, file=sys.stderr)
            print(f"Request failed with status code {r.status_code}.", file=sys.stderr)
        sys.exit(1)

    print("Automation applied successfully!")


def validate(args):
    headers = {"Accept": "application/json", "Content-Type": "application/json"}
    request_url = f"{base_url}/automations/validate"

    with open(args.filepath, "r") as yaml_in:
        yaml_object = yaml.safe_load(yaml_in)
        convert_yaml(yaml_object)

    # Useful for debugging
    #
    # with open("saved.json", "w") as f:
    #    json.dump(yaml_object, f, indent=2, default=dict)

    json_string = json.dumps(yaml_object, default=str)

    r = session.post(request_url, data=json_string, headers=headers)
    if not r.ok:
        try:
            print(f"Request failed with status code {r.status_code}", file=sys.stderr)
            data = r.json()

            if "invalidRules" in data:
                for invalid_rule in data["invalidRules"]:
                    print_invalid_rule(invalid_rule)
            elif "errors" in data:
                print_syntax_error(data["errors"])
        except Exception as e:
            print(e, file=sys.stderr)
            print(f"Request failed with status code {r.status_code}.", file=sys.stderr)
        sys.exit(1)

    print("Validation was successful!")


def rules(args):
    headers = {"Accept": "application/json", "Content-Type": "application/json"}
    request_url = f"{base_url}/automations/validate"

    with open(args.filepath, "r") as yaml_in:
        yaml_object = yaml.safe_load(yaml_in)
        convert_yaml(yaml_object)

    # Useful for debugging
    #
    # with open("saved.json", "w") as f:
    #    json.dump(yaml_object, f, indent=2, default=dict)

    json_string = json.dumps(yaml_object, default=str)

    r = session.post(request_url, data=json_string, headers=headers)
    if not r.ok:
        try:
            print(f"Request failed with status code {r.status_code}", file=sys.stderr)
            data = r.json()

            if "invalidRules" in data:
                for invalid_rule in data["invalidRules"]:
                    print_invalid_rule(invalid_rule)
            elif "errors" in data:
                print_syntax_error(data["errors"])
        except Exception as e:
            print(e, file=sys.stderr)
            print(f"Request failed with status code {r.status_code}.", file=sys.stderr)
        sys.exit(1)

    print("Validation was successful!")


def users(args):
    pass


subparsers = parser.add_subparsers(help="Subcommand help")

# Accept
accept_subparser = subparsers.add_parser("accept", help="Accept the device")
accept_subparser.add_argument(
    "device", type=str, help="Name (default) or the EUI (-d option) of the device"
)
accept_subparser.add_argument(
    "-d", "--by-eui", help="Accept by the EUI of the device", action="store_true"
)
accept_subparser.add_argument(
    "-v", "--verbose", help="Verbose mode", action="store_true"
)
accept_subparser.set_defaults(func=accept)

# Disconnect
disconnect_subparser = subparsers.add_parser("disconnect", help="Disconnect the device")
disconnect_subparser.add_argument(
    "device", type=str, help="Name (default) or the EUI (-d option) of the device"
)
disconnect_subparser.add_argument(
    "-d", "--by-eui", help="Accept by the EUI of the device", action="store_true"
)
disconnect_subparser.add_argument(
    "-f", "--force", help="Force disconnect", action="store_true"
)
disconnect_subparser.add_argument(
    "-v", "--verbose", help="Verbose mode", action="store_true"
)
disconnect_subparser.set_defaults(func=disconnect)

# Ignore
ignore_subparser = subparsers.add_parser("ignore", help="Ignore the device")
ignore_subparser.add_argument(
    "-d", "--by-eui", help="Accept by the EUI of the device", action="store_true"
)
ignore_subparser.add_argument(
    "-r", "--revert", help="Revert the ignore", action="store_true"
)
ignore_subparser.add_argument(
    "device", type=str, help="Name (default) or the EUI (-d option) of the device"
)
ignore_subparser.add_argument(
    "-v", "--verbose", help="Verbose mode", action="store_true"
)
ignore_subparser.set_defaults(func=ignore)

# List devices
list_subparser = subparsers.add_parser("list", help="List devices")
list_subparser.set_defaults(func=list_devices)
list_subparser.add_argument(
    "-v", "--verbose", help="Verbose output", action="store_true"
)
list_subparser.add_argument(
    "-p", "--pending", help="List pending devices", action="store_true"
)
list_subparser.add_argument(
    "-a", "--active", help="List active devices", action="store_true"
)
list_subparser.add_argument(
    "-i", "--ignored", help="List ignored devices", action="store_true"
)
list_subparser.add_argument(
    "-d", "--disconnected", help="List disconnected devices", action="store_true"
)
list_subparser.set_defaults(func=list_devices)

# Device info
device_subparser = subparsers.add_parser(
    "device", help="Show information about the device"
)
device_subparser.add_argument(
    "-d", "--by-eui", help="Accept by the EUI of the device", action="store_true"
)
device_subparser.add_argument(
    "-v", "--verbose", help="Verbose mode", action="store_true"
)
device_subparser.add_argument(
    "device", type=str, help="Name (default) or the EUI (-d option) of the device"
)
device_subparser.set_defaults(func=device)

# Validate
validate_subparser = subparsers.add_parser(
    "validate", help="Validate the automation file"
)
validate_subparser.add_argument(
    "filepath", type=str, help="Path to the automation file"
)
validate_subparser.set_defaults(func=validate)

# Apply
apply_subparser = subparsers.add_parser("apply", help="Apply the automation file")
apply_subparser.add_argument("filepath", type=str, help="Path to the automation file")
apply_subparser.set_defaults(func=apply)

# Users
users_subparser = subparsers.add_parser(
    "users", help="Show information about the users"
)
device_subparser.set_defaults(func=users)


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
