#!/usr/bin/env python3
import argparse
from dataclasses import asdict, dataclass
from datetime import datetime, timezone
from importlib.resources import files as resource_files
import importlib.util
import json
import logging
from pathlib import Path
import platform
import random
import shutil
import statistics
import string
import subprocess
import sys
import tempfile
from types import ModuleType
from typing import Any

import google.protobuf
from google.protobuf.json_format import MessageToJson
from google.protobuf.message import Message

logger = logging.getLogger("protobuf_benchmark")

STRING_ALPHABET = string.ascii_letters + string.digits + " _-.,:/"


@dataclass(frozen=True)
class SampleResult:
    sample_index: int
    protobuf_bytes: int
    json_bytes: int
    diff_percent: float
    protobuf_hex: str
    minimal_json: str


@dataclass(frozen=True)
class MessageBenchmark:
    label: str
    sample_count: int
    avg_protobuf_bytes: float
    avg_json_bytes: float
    mean_diff_percent: float
    std_diff_percent: float
    samples: list[SampleResult]


def setup_logging(verbose: bool) -> None:
    level = logging.DEBUG if verbose else logging.INFO
    handler = logging.StreamHandler(sys.stderr)
    handler.setFormatter(
        logging.Formatter(
            fmt="%(asctime)s [%(levelname)-7s] %(message)s",
            datefmt="%H:%M:%S",
        )
    )
    logger.setLevel(level)
    logger.handlers.clear()
    logger.addHandler(handler)
    logger.propagate = False


def log_test_environment(
    args: argparse.Namespace,
    *,
    proto_resolved: Path,
    audit_resolved: Path,
) -> None:
    lines = [
        "=" * 68,
        "SERIALIZATION BENCHMARK ENVIRONMENT & PARAMETERS",
        "=" * 68,
        f"  Proto schema           : {proto_resolved}",
        f"  Audit JSON output      : {audit_resolved}",
        f"  Samples per type (N)   : {args.samples}",
        f"  Max string length      : {args.max_str_len} chars (range: 1..{args.max_str_len})",
        f"  Max repeated items     : {args.max_repeated}",
        f"  Random seed            : {args.seed}",
        f"  JSON snake_case        : {args.snake_case}",
        f"  JSON enum as int       : {args.enum_ints}",
        f"  Log level              : {'DEBUG' if args.verbose else 'INFO'} (stream: stderr)",
        f"  Python / OS            : {platform.python_version()} ({platform.system()} {platform.release()})",
        f"  Protobuf library       : {google.protobuf.__version__}",
        "=" * 68,
    ]
    for line in lines:
        logger.info(line)


def resolve_nanopb_proto(
    proto_path: Path,
    extra_include: Path | None,
) -> tuple[Path, list[str]]:
    """Locate nanopb.proto (or create a stub) and return its path plus ordered include dirs."""
    include_dirs: list[str] = []
    nanopb_file: Path | None = None

    def add_include(directory: Path) -> None:
        resolved = str(directory.resolve())
        if resolved not in include_dirs:
            include_dirs.append(resolved)

    if extra_include is not None:
        if extra_include.is_file():
            nanopb_file = extra_include.resolve()
            add_include(nanopb_file.parent)
        elif extra_include.is_dir():
            add_include(extra_include)
            candidate = extra_include / "nanopb.proto"
            if candidate.is_file():
                nanopb_file = candidate.resolve()
        else:
            raise FileNotFoundError(f"Include path does not exist: {extra_include}")

    add_include(proto_path.parent)
    sibling_nanopb = proto_path.parent / "nanopb.proto"
    if nanopb_file is None and sibling_nanopb.is_file():
        nanopb_file = sibling_nanopb.resolve()

    if nanopb_file is None:
        raise FileNotFoundError("No nanopb proto file found")

    logger.debug("Using nanopb.proto from: %s", nanopb_file)
    return nanopb_file, include_dirs


def compile_proto(
    proto_path: Path, build_dir: Path, extra_include: Path | None
) -> ModuleType:
    """Compile both nanopb.proto and the target .proto schema into Python *_pb2 modules."""
    logger.info("Compiling schema: %s", proto_path.name)
    nanopb_file, include_dirs = resolve_nanopb_proto(proto_path, extra_include)

    out_dir = (build_dir / "generated").resolve()
    out_dir.mkdir(parents=True, exist_ok=True)

    proto_inputs = [str(nanopb_file)]
    if nanopb_file != proto_path.resolve():
        proto_inputs.append(str(proto_path.resolve()))

    args = [
        *[f"-I{inc}" for inc in include_dirs],
        f"--python_out={out_dir}",
        *proto_inputs,
    ]

    try:
        from grpc_tools import protoc  # type: ignore[import-untyped]

        well_known_protos = str(resource_files("grpc_tools") / "_proto")
        logger.debug("Using grpc_tools.protoc (include dirs: %s)", include_dirs)
        rc = protoc.main(["grpc_tools.protoc", f"-I{well_known_protos}", *args])
        if rc != 0:
            raise RuntimeError(f"grpc_tools.protoc exited with non-zero status {rc}")
    except ImportError:
        protoc_bin = shutil.which("protoc")
        if protoc_bin is None:
            raise RuntimeError(
                "Install 'grpcio-tools' or ensure 'protoc' is available in PATH."
            )
        logger.debug("Using system protoc binary: %s", protoc_bin)
        subprocess.run([protoc_bin, *args], check=True)

    out_dir_str = str(out_dir)
    if out_dir_str not in sys.path:
        sys.path.insert(0, out_dir_str)

    pb2_name = f"{proto_path.stem}_pb2.py"
    pb2_matches = list(out_dir.rglob(pb2_name))
    if not pb2_matches:
        raise FileNotFoundError(f"Compiler did not produce {pb2_name} in {out_dir}.")

    pb2_path = pb2_matches[0]
    spec = importlib.util.spec_from_file_location("protocol_pb2", pb2_path)
    if spec is None or spec.loader is None:
        raise ImportError(f"Unable to create module spec from {pb2_path}")

    module = importlib.util.module_from_spec(spec)
    sys.modules["protocol_pb2"] = module
    spec.loader.exec_module(module)
    logger.info("Schema compilation succeeded (%s)", pb2_path.name)
    return module


def random_string(rng: random.Random, max_len: int) -> str:
    length = rng.randint(1, max_len)
    return "".join(rng.choices(STRING_ALPHABET, k=length))


def build_random_samples(
    pb2: ModuleType,
    rng: random.Random,
    *,
    count: int,
    max_str_len: int,
    max_repeated: int,
) -> dict[str, list[Message]]:
    logger.info(
        "Generating %d random samples for each of the 5 message types...", count
    )

    valid_sensor_types = [
        v
        for k, v in pb2.SensorValueType.items()
        if k != "SENSOR_VALUE_TYPE_UNSPECIFIED"
    ]
    valid_semantics = [
        v for k, v in pb2.SensorSemantics.items() if k != "SENSOR_SEMANTICS_UNSPECIFIED"
    ]
    valid_func_arg_types = [
        v for k, v in pb2.FuncArgType.items() if k != "FUNC_ARG_TYPE_UNSPECIFIED"
    ]

    # 1. Uplink -> Report
    uplink_reports: list[Message] = []
    for _ in range(count):
        msg = pb2.Uplink()
        msg.report.sensor_id = rng.randint(1, 2_147_483_647)
        variant = rng.choice(["int", "float", "str", "bool"])
        if variant == "int":
            msg.report.int_val = rng.randint(-2_147_483_648, 2_147_483_647)
        elif variant == "float":
            msg.report.float_val = rng.uniform(-1e5, 1e5)
        elif variant == "str":
            msg.report.str_val = random_string(rng, max_str_len)
        else:
            msg.report.bool_val = rng.choice([True, False])
        uplink_reports.append(msg)
    logger.debug("Generated %d Uplink Report messages", len(uplink_reports))

    # 2. Uplink -> Capabilities
    uplink_capabilities: list[Message] = []
    for _ in range(count):
        msg = pb2.Uplink()
        msg.capabilities.device_name = random_string(rng, max_str_len)

        num_sensors = rng.randint(1, max_repeated)
        for s_idx in range(1, num_sensors + 1):
            sensor = msg.capabilities.sensors.add()
            sensor.id = s_idx
            sensor.name = random_string(rng, max_str_len)
            sensor.description = random_string(rng, max_str_len)
            sensor.value_type = rng.choice(valid_sensor_types)
            sensor.semantics = rng.choice(valid_semantics)
            if rng.choice([True, False]):
                sensor.unit = random_string(rng, max_str_len)

        num_functions = rng.randint(1, max_repeated)
        for f_idx in range(1, num_functions + 1):
            func = msg.capabilities.functions.add()
            func.id = f_idx
            func.name = random_string(rng, max_str_len)
            func.description = random_string(rng, max_str_len)
            func.arg_type = rng.choice(valid_func_arg_types)

        uplink_capabilities.append(msg)
    logger.debug("Generated %d Uplink Capabilities messages", len(uplink_capabilities))

    # 3. Uplink -> UpPing
    uplink_pings: list[Message] = []
    for _ in range(count):
        msg = pb2.Uplink()
        msg.ping.type = pb2.UP_PING_TYPE_HELLO
        uplink_pings.append(msg)
    logger.debug("Generated %d Uplink UpPing messages", len(uplink_pings))

    # 4. Downlink -> Call
    downlink_calls: list[Message] = []
    for _ in range(count):
        msg = pb2.Downlink()
        msg.call.function_id = rng.randint(1, 2_147_483_647)
        variant = rng.choice(["void", "int", "float", "str", "bool"])
        if variant == "int":
            msg.call.int_val = rng.randint(-2_147_483_648, 2_147_483_647)
        elif variant == "float":
            msg.call.float_val = rng.uniform(-1e5, 1e5)
        elif variant == "str":
            msg.call.str_val = random_string(rng, max_str_len)
        elif variant == "bool":
            msg.call.bool_val = rng.choice([True, False])
        # variant == "void" leaves the oneof unset (corresponding to FUNC_ARG_TYPE_VOID)

        if rng.choice([True, False]):
            msg.call.wake_after_secs = rng.randint(1, 86_400)
        downlink_calls.append(msg)
    logger.debug("Generated %d Downlink Call messages", len(downlink_calls))

    # 5. Downlink -> DownPing
    downlink_pings: list[Message] = []
    for _ in range(count):
        msg = pb2.Downlink()
        msg.ping.type = rng.choice(
            [
                pb2.DOWN_PING_TYPE_HELLO,
                pb2.DOWN_PING_TYPE_DISCONNECT,
            ]
        )
        downlink_pings.append(msg)
    logger.debug("Generated %d Downlink DownPing messages", len(downlink_pings))

    return {
        "Uplink Report": uplink_reports,
        "Uplink Capabilities": uplink_capabilities,
        "Uplink UpPing": uplink_pings,
        "Downlink Call": downlink_calls,
        "Downlink DownPing": downlink_pings,
    }


def serialize_minimal_json(
    msg: Message,
    *,
    preserve_proto_names: bool = False,
    use_enum_ints: bool = False,
) -> str:
    """Serialize a Protobuf message into minified JSON with no extraneous whitespace."""
    raw = MessageToJson(
        msg,
        preserving_proto_field_name=preserve_proto_names,
        use_integers_for_enums=use_enum_ints,
    )
    parsed = json.loads(raw)
    return json.dumps(parsed, separators=(",", ":"), ensure_ascii=False)


def evaluate_messages(
    samples_by_type: dict[str, list[Message]],
    *,
    preserve_proto_names: bool = False,
    use_enum_ints: bool = False,
) -> list[MessageBenchmark]:
    """Compare wire sizes and compute mean and sample standard deviation per message type."""
    results: list[MessageBenchmark] = []

    for label, messages in samples_by_type.items():
        logger.info("Benchmarking message type: %-22s (N = %d)", label, len(messages))
        sample_results: list[SampleResult] = []

        for idx, msg in enumerate(messages, start=1):
            pb_raw = msg.SerializeToString()
            min_json = serialize_minimal_json(
                msg,
                preserve_proto_names=preserve_proto_names,
                use_enum_ints=use_enum_ints,
            )
            pb_size = len(pb_raw)
            json_size = len(min_json.encode("utf-8"))
            diff_pct = ((pb_size - json_size) / json_size) * 100.0

            logger.debug(
                "  [%s #%d] PB=%d B | JSON=%d B | diff=%+.2f%% | json=%s",
                label,
                idx,
                pb_size,
                json_size,
                diff_pct,
                min_json if len(min_json) <= 120 else min_json[:117] + "...",
            )

            sample_results.append(
                SampleResult(
                    sample_index=idx,
                    protobuf_bytes=pb_size,
                    json_bytes=json_size,
                    diff_percent=diff_pct,
                    protobuf_hex=pb_raw.hex(" "),
                    minimal_json=min_json,
                )
            )

        diffs = [s.diff_percent for s in sample_results]
        mean_diff = statistics.mean(diffs)
        std_diff = statistics.stdev(diffs) if len(diffs) >= 2 else 0.0
        avg_pb = statistics.mean(s.protobuf_bytes for s in sample_results)
        avg_json = statistics.mean(s.json_bytes for s in sample_results)

        logger.info(
            "  -> Result %-22s: avg PB=%6.1f B, avg JSON=%6.1f B | mean=%+.1f%%, std=%.1f%%",
            label,
            avg_pb,
            avg_json,
            mean_diff,
            std_diff,
        )

        results.append(
            MessageBenchmark(
                label=label,
                sample_count=len(sample_results),
                avg_protobuf_bytes=round(avg_pb, 2),
                avg_json_bytes=round(avg_json, 2),
                mean_diff_percent=round(mean_diff, 1),
                std_diff_percent=round(std_diff, 1),
                samples=sample_results,
            )
        )

    return results


def write_audit_file(
    audit_path: Path,
    benchmarks: list[MessageBenchmark],
    *,
    args: argparse.Namespace,
    proto_file: str,
) -> None:
    """Write the full benchmark audit (including minified JSON payloads) as compact JSON."""
    all_diffs = [s.diff_percent for b in benchmarks for s in b.samples]
    overall_mean = round(statistics.mean(all_diffs), 1)
    overall_std = round(statistics.stdev(all_diffs) if len(all_diffs) >= 2 else 0.0, 1)

    payload: dict[str, Any] = {
        "generated_at_utc": datetime.now(timezone.utc).isoformat(),
        "environment": {
            "python_version": platform.python_version(),
            "protobuf_version": google.protobuf.__version__,
            "platform": platform.platform(),
        },
        "parameters": {
            "proto_file": proto_file,
            "samples_per_type": args.samples,
            "max_str_len": args.max_str_len,
            "max_repeated": args.max_repeated,
            "random_seed": args.seed,
            "snake_case": args.snake_case,
            "enum_ints": args.enum_ints,
        },
        "formula": "(protobuf_bytes - json_bytes) / json_bytes * 100",
        "overall_mean_diff_percent": overall_mean,
        "overall_std_diff_percent": overall_std,
        "results": [asdict(b) for b in benchmarks],
    }

    compact_audit = json.dumps(
        payload, separators=(",", ":"), ensure_ascii=False, indent=2
    )
    audit_path.write_text(compact_audit + "\n", encoding="utf-8")
    logger.info(
        "Wrote compact audit file (%d bytes, non-pretty JSON): %s",
        audit_path.stat().st_size,
        audit_path,
    )


def format_typst_output(
    benchmarks: list[MessageBenchmark],
    *,
    samples_count: int,
    max_str_len: int,
    seed: int,
) -> str:
    """Render a clean Typst figure/table snippet for stdout."""
    all_diffs = [s.diff_percent for b in benchmarks for s in b.samples]

    overall_diff_mean = statistics.mean(all_diffs)
    overall_diff_std = statistics.stdev(all_diffs) if len(all_diffs) >= 2 else 0.0

    logger.info(
        "Global summary (N=%d x %d = %d messages): mean=%+.1f%%, std=%.1f%%",
        len(benchmarks),
        samples_count,
        len(all_diffs),
        overall_diff_mean,
        overall_diff_std,
    )

    rows: list[str] = []
    for b in benchmarks:
        rows.append(
            f"    [{b.label}],  [${b.mean_diff_percent:.1f}$], [${b.std_diff_percent:.1f}$],"
        )
    rows.append(
        f"    [*Podsumowanie*], [*${overall_diff_mean:.1f}$*], [*${overall_diff_std:.1f}$*],"
    )

    rows_block = "\n".join(rows)
    return (
        f"// Generated automatically (N={samples_count}, max_str_len={max_str_len}, seed={seed})\n"
        "#figure(\n"
        f"  caption: [Testy wydajności serializacji Protobuf względem JSON ($N = {samples_count}$ próbek)],\n"
        ")[\n"
        "  #set par(justify: false)\n"
        "  #table(\n"
        "    columns: (2fr, 1fr, 1fr),\n"
        "    align: (left + horizon, center, center),\n"
        "    fill: (_, y) => if y == 0 { luma(215) } else if calc.odd(y) { luma(235) } else { white },\n"
        "\n"
        "    [*Typ wiadomości*],\n"
        "    [*Średnia różnica rozmiaru \\[%\\]*],\n"
        "    [*Odchylenie standardowe \\[%\\]*],\n"
        "\n"
        f"{rows_block}\n"
        "  )\n"
        "]"
    )


def positive_int(value: str) -> int:
    ivalue = int(value)
    if ivalue < 1:
        raise argparse.ArgumentTypeError(f"Value must be >= 1, got: {value}")
    return ivalue


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(
        description="Benchmark Protobuf wire size against minified JSON for the Loris protocol."
    )
    parser.add_argument("proto", type=Path, help="Path to the protocol .proto file")
    parser.add_argument(
        "-n",
        "--samples",
        type=positive_int,
        default=100,
        help="Number of random samples (N) per message type (default: 100)",
    )
    parser.add_argument(
        "--max-str-len",
        type=positive_int,
        default=150,
        help="Maximum length of randomly generated strings (default: 150)",
    )
    parser.add_argument(
        "--max-repeated",
        type=positive_int,
        default=5,
        help="Maximum number of repeated sensors/functions in Capabilities (default: 5)",
    )
    parser.add_argument(
        "-o",
        "--audit-out",
        type=Path,
        default=Path("protobuf_audit.json"),
        help="Output path for the compact JSON audit file (default: protobuf_audit.json)",
    )
    parser.add_argument(
        "-I",
        "--include",
        type=Path,
        default=None,
        help="Optional include directory or direct path to nanopb.proto",
    )
    parser.add_argument(
        "--seed",
        type=int,
        default=44,
        help="Random seed for reproducible benchmark runs (default: 44)",
    )
    parser.add_argument(
        "--snake-case",
        action="store_true",
        help="Preserve snake_case field names in JSON instead of lowerCamelCase",
    )
    parser.add_argument(
        "--enum-ints",
        action="store_true",
        help="Serialize enum values as integers instead of string names in JSON",
    )
    parser.add_argument(
        "-v",
        "--verbose",
        action="store_true",
        help="Enable per-sample DEBUG logging on stderr",
    )
    return parser.parse_args()


def main() -> None:
    args = parse_args()
    setup_logging(args.verbose)

    if not args.proto.is_file():
        logger.error("Schema file not found: %s", args.proto)
        sys.exit(1)

    proto_resolved = args.proto.resolve()
    audit_resolved = args.audit_out.resolve()

    log_test_environment(
        args,
        proto_resolved=proto_resolved,
        audit_resolved=audit_resolved,
    )

    with tempfile.TemporaryDirectory() as tmp:
        pb2 = compile_proto(proto_resolved, Path(tmp), args.include)
        rng = random.Random(args.seed)
        samples = build_random_samples(
            pb2,
            rng,
            count=args.samples,
            max_str_len=args.max_str_len,
            max_repeated=args.max_repeated,
        )
        benchmarks = evaluate_messages(
            samples,
            preserve_proto_names=args.snake_case,
            use_enum_ints=args.enum_ints,
        )
        write_audit_file(
            audit_resolved,
            benchmarks,
            args=args,
            proto_file=str(proto_resolved),
        )
        typst_code = format_typst_output(
            benchmarks,
            samples_count=args.samples,
            max_str_len=args.max_str_len,
            seed=args.seed,
        )

    print(typst_code)


if __name__ == "__main__":
    main()
