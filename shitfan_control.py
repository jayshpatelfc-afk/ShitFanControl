"""ShitFanControl CLI using the GPL-licensed OmenMon hardware backend."""
import argparse
import ctypes
import csv
import io
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import textwrap
import xml.etree.ElementTree as ET
APP_DIR = (
    Path(sys.executable).resolve().parent
    if getattr(sys, "frozen", False)
    else Path(__file__).resolve().parent
)
DEFAULT_FAN_LEVEL_MIN = 20
DEFAULT_FAN_LEVEL_MAX = 55
AUTO_MODES = ("Default", "Performance", "Cool")
GPU_QUERY = "name,temperature.gpu,utilization.gpu,fan.speed,power.draw"
ANSI_RESET = "\033[0m"
ANSI_CYAN = "\033[96m"
ANSI_MAGENTA = "\033[95m"
ANSI_GREEN = "\033[92m"
ANSI_YELLOW = "\033[93m"
ANSI_RED = "\033[91m"
class FanCliError(Exception):
    """A user-facing fan-control error."""
def enable_ansi():
    if os.name != "nt" or not sys.stdout.isatty():
        return
    try:
        kernel32 = ctypes.windll.kernel32
        handle = kernel32.GetStdHandle(-11)
        mode = ctypes.c_uint()
        if kernel32.GetConsoleMode(handle, ctypes.byref(mode)):
            kernel32.SetConsoleMode(handle, mode.value | 0x0004)
    except (AttributeError, OSError):
        pass
def color(text, ansi):
    if sys.stdout.isatty():
        return ansi + text + ANSI_RESET
    return text
def print_banner():
    print_panel(
        "SHITFAN CONTROL",
        [
            "HP fan control and hardware telemetry",
            "ShitFanControl GPL backend | BIOS + embedded controller",
            "Fan-off is disabled for safety",
        ],
        ANSI_CYAN,
    )
def render_panel(title, rows, width=None):
    rows = [str(row) for row in rows]
    terminal_width = width or shutil.get_terminal_size((80, 24)).columns
    max_width = max(24, min(78, terminal_width - 2))
    panel_width = min(
        max_width,
        max(24, max([len(title)] + [len(row) for row in rows]) + 4),
    )
    content_width = panel_width - 4
    content = []
    for row in [title] + rows:
        content.extend(
            textwrap.wrap(row, width=content_width) if row else [""]
        )
    border = "+" + ("-" * (panel_width - 2)) + "+"
    lines = [border]
    lines.extend("| " + row.ljust(content_width) + " |" for row in content)
    lines.append(border)
    return "\n".join(lines)
def print_panel(title, rows, accent=ANSI_CYAN, stream=None):
    print(color(render_panel(title, rows), accent), file=stream or sys.stdout)
def print_result(message, accent=ANSI_GREEN):
    print_panel("RESULT", [message], accent)
def find_backend():
    current_executable = (
        Path(sys.executable).resolve()
        if getattr(sys, "frozen", False)
        else None
    )
    for candidate in (
        APP_DIR / "Bin" / "ShitFanControl.exe",
        APP_DIR / "ShitFanControl.exe",
        APP_DIR / "Bin" / "OmenMon.exe",
        APP_DIR / "OmenMon.exe",
    ):
        if candidate.is_file() and (
            current_executable is None
            or candidate.resolve() != current_executable
        ):
            return candidate
    raise FanCliError(
        "No hardware backend found. Build ShitFanControl.csproj or place the "
        "unmodified OmenMon.exe release in Bin\\ with its OmenMon.xml."
    )
def load_fan_levels(executable):
    config_names = ("ShitFanControl.xml", "OmenMon.xml")
    config_path = None
    for directory in (Path(executable).parent, APP_DIR):
        for name in config_names:
            candidate = directory / name
            if candidate.is_file():
                config_path = candidate
                break
        if config_path is not None:
            break
    if config_path is None:
        return DEFAULT_FAN_LEVEL_MIN, DEFAULT_FAN_LEVEL_MAX
    try:
        root = ET.parse(str(config_path)).getroot()
        minimum_node = root.find(".//FanLevelMin")
        maximum_node = root.find(".//FanLevelMax")
        minimum = int(minimum_node.text) if minimum_node is not None else DEFAULT_FAN_LEVEL_MIN
        maximum = int(maximum_node.text) if maximum_node is not None else DEFAULT_FAN_LEVEL_MAX
    except (ET.ParseError, OSError, TypeError, ValueError) as error:
        raise FanCliError(
            "Could not read fan-level limits from " + str(config_path) + ": " + str(error)
        )
    if minimum < 1 or maximum < minimum or maximum > 255:
        raise FanCliError("Invalid FanLevelMin/FanLevelMax in " + str(config_path) + ".")
    return minimum, maximum
def percent_to_level(percent, minimum, maximum):
    if percent < 1 or percent > 100:
        raise FanCliError("Fan percentages must be between 1 and 100.")
    return minimum + ((maximum - minimum) * (percent - 1) + 49) // 99
class FanController:
    def __init__(self, executable, minimum, maximum, runner=None):
        self.executable = Path(executable)
        self.minimum = minimum
        self.maximum = maximum
        self.runner = runner or subprocess.run
    def _run(self, *operations):
        try:
            result = self.runner(
                [str(self.executable)] + list(operations),
                cwd=str(self.executable.parent),
                timeout=60,
                check=False,
            )
        except (OSError, subprocess.TimeoutExpired) as error:
            raise FanCliError("The OmenMon hardware backend could not run: " + str(error))
        if result.returncode != 0:
            raise FanCliError(
                "The hardware backend returned exit code {0}. "
                "Check its output and verify this model supports the requested BIOS control.".format(
                    result.returncode
                )
            )
    def status(self):
        self._run("-Bios", "FanCount", "FanType", "FanLevel", "FanMax")
        self._run("-Ec", "HPCM", "RPM0(2)", "RPM2(2)")
    def auto(self, mode="Default"):
        if mode not in AUTO_MODES:
            raise FanCliError("Unsupported automatic fan mode: " + str(mode))
        self._run(
            "-Bios",
            "FanMax=false",
            "FanLevel=255,255",
            "FanMode=" + mode,
        )
    def maximum_speed(self):
        self._run("-Bios", "FanMax=true")
    def manual(self, cpu_percent, gpu_percent):
        cpu_level = percent_to_level(cpu_percent, self.minimum, self.maximum)
        gpu_level = percent_to_level(gpu_percent, self.minimum, self.maximum)
        self._run(
            "-Bios",
            "FanMax=false",
            "FanLevel={0},{1}".format(cpu_level, gpu_level),
        )
        return cpu_level, gpu_level
def read_system_telemetry(runner=None):
    runner = runner or subprocess.run
    script = (
        "$ErrorActionPreference = 'Stop'; "
        "$computer = Get-CimInstance -ClassName Win32_ComputerSystem; "
        "$processors = @(Get-CimInstance -ClassName Win32_Processor); "
        "$cpuLoad = if ($processors.Count -gt 0) { "
        "[math]::Round(($processors | Measure-Object -Property LoadPercentage "
        "-Average).Average, 1) } else { $null }; "
        "$zones = @(Get-CimInstance -Namespace root/wmi "
        "-ClassName MSAcpi_ThermalZoneTemperature -ErrorAction SilentlyContinue "
        "| ForEach-Object { [pscustomobject]@{ Name = $_.InstanceName; "
        "Celsius = [math]::Round(($_.CurrentTemperature / 10) - 273.15, 1) } }); "
        "[pscustomobject]@{ Model = $computer.Model; "
        "CpuName = (($processors | Select-Object -ExpandProperty Name) -join ', '); "
        "CpuLoadPercent = $cpuLoad; ThermalZones = $zones } "
        "| ConvertTo-Json -Compress -Depth 4"
    )
    try:
        result = runner(
            ["powershell.exe", "-NoProfile", "-NonInteractive", "-Command", script],
            capture_output=True,
            text=True,
            timeout=20,
            check=False,
        )
    except (OSError, subprocess.TimeoutExpired) as error:
        raise FanCliError("Could not query Windows telemetry: " + str(error))
    if result.returncode != 0:
        message = result.stderr.strip() or "PowerShell returned exit code {0}".format(
            result.returncode
        )
        raise FanCliError("Could not query Windows telemetry: " + message)
    try:
        data = json.loads(result.stdout)
    except (TypeError, ValueError) as error:
        raise FanCliError("Windows returned invalid telemetry data: " + str(error))
    if not isinstance(data, dict):
        raise FanCliError("Windows returned telemetry in an unexpected format.")
    zones = data.get("ThermalZones") or []
    data["ThermalZones"] = [zones] if isinstance(zones, dict) else zones
    return data
def read_gpu_telemetry(runner=None, executable=None):
    runner = runner or subprocess.run
    executable = executable or shutil.which("nvidia-smi")
    if not executable:
        return None
    try:
        result = runner(
            [
                executable,
                "--query-gpu=" + GPU_QUERY,
                "--format=csv,noheader,nounits",
            ],
            capture_output=True,
            text=True,
            timeout=10,
            check=False,
        )
    except (OSError, subprocess.TimeoutExpired) as error:
        raise FanCliError("Could not query NVIDIA telemetry: " + str(error))
    if result.returncode != 0:
        message = result.stderr.strip() or "nvidia-smi returned exit code {0}".format(
            result.returncode
        )
        raise FanCliError("Could not query NVIDIA telemetry: " + message)
    return parse_gpu_telemetry(result.stdout)
def parse_gpu_telemetry(output):
    rows = []
    for row in csv.reader(io.StringIO(output)):
        if not row:
            continue
        if len(row) != 5:
            raise FanCliError("NVIDIA telemetry returned an unexpected number of fields.")
        rows.append([value.strip() for value in row])
    return rows
def format_telemetry(system, gpus):
    lines = [
        "LAPTOP      : " + str(system.get("Model") or "Not reported"),
        "PROCESSOR   : " + str(system.get("CpuName") or "Not reported"),
    ]
    cpu_load = system.get("CpuLoadPercent")
    lines.append(
        "CPU LOAD    : {0}".format(
            "Not reported" if cpu_load is None else str(cpu_load) + "%"
        )
    )
    zones = system.get("ThermalZones") or []
    if zones:
        for zone in zones:
            lines.append(
                "ACPI TEMP   : {0} - {1} C".format(
                    zone.get("Name") or "ACPI thermal zone",
                    zone.get("Celsius", "Not reported"),
                )
            )
    else:
        lines.append("ACPI TEMP   : Not exposed by Windows")
    if gpus is None:
        lines.append("NVIDIA GPU  : nvidia-smi is not available")
    elif not gpus:
        lines.append("NVIDIA GPU  : No GPU data returned")
    else:
        for index, (name, temperature, utilization, fan_speed, power) in enumerate(gpus):
            lines.append("GPU {0}       : {1}".format(index, name))
            lines.append(
                "  TEMP {0} | LOAD {1} | FAN {2} | POWER {3}".format(
                    _with_unit(temperature, " C"),
                    _with_unit(utilization, "%"),
                    _with_unit(fan_speed, "%"),
                    _with_unit(power, " W"),
                )
            )
    return "\n".join(lines)
def _with_unit(value, unit):
    if not value or value.strip().lower() in ("n/a", "[n/a]", "not supported"):
        return "Not reported"
    return value + unit
def build_parser():
    parser = argparse.ArgumentParser(
        prog="shitfan_control.py",
        description="Control supported HP laptop fans and view available telemetry.",
        formatter_class=argparse.RawDescriptionHelpFormatter,
        epilog=(
            "Examples:\n"
            "  python shitfan_control.py status\n"
            "  python shitfan_control.py auto --mode Performance\n"
            "  python shitfan_control.py manual --cpu 70 --gpu 65\n\n"
            "Fan percentages map to configured BIOS levels, not guaranteed PWM duty. "
            "Fan-off is disabled."
        ),
    )
    commands = parser.add_subparsers(dest="command", title="commands")
    commands.add_parser("status", help="show fan state, RPM registers, and telemetry")
    auto_parser = commands.add_parser("auto", help="restore automatic fan control")
    auto_parser.add_argument(
        "--mode",
        choices=AUTO_MODES,
        default="Default",
        help="BIOS profile (default: Default)",
    )
    commands.add_parser("max", help="request the BIOS maximum-fan mode")
    manual_parser = commands.add_parser("manual", help="set CPU/GPU fan levels")
    manual_parser.add_argument(
        "--cpu", required=True, type=int, metavar="PERCENT", help="CPU fan level percent"
    )
    manual_parser.add_argument(
        "--gpu", required=True, type=int, metavar="PERCENT", help="GPU fan level percent"
    )
    return parser
def is_admin():
    try:
        return bool(ctypes.windll.shell32.IsUserAnAdmin())
    except (AttributeError, OSError):
        return False
def relaunch_as_admin():
    parameters = subprocess.list2cmdline(
        [str(Path(__file__).resolve())] + sys.argv[1:]
    )
    result = ctypes.windll.shell32.ShellExecuteW(
        None, "runas", sys.executable, parameters, str(APP_DIR), 1
    )
    if result <= 32:
        if result == 1223:
            raise FanCliError("Administrator approval was canceled.")
        raise FanCliError(
            "Could not start the elevated CLI (Windows error {0}).".format(result)
        )
def interactive_menu(controller):
    while True:
        print_panel(
            "FAN CONTROL MENU",
            [
                "1  Automatic BIOS control",
                "2  Manual CPU/GPU fan levels",
                "3  Maximum fan mode",
                "4  Fan status and telemetry",
                "Q  Quit",
                "Manual range: 1% to 100% (BIOS fan-level scale)",
            ],
            ANSI_CYAN,
        )
        choice = input(color("Select [1-4/Q]: ", ANSI_MAGENTA)).strip().lower()
        try:
            if choice == "1":
                mode = input("BIOS profile [Default/Performance/Cool] (Default): ").strip()
                controller.auto(mode or "Default")
                print_result("Automatic fan control restored.")
            elif choice == "2":
                cpu_percent = int(input("CPU fan level percent: ").strip())
                gpu_percent = int(input("GPU fan level percent: ").strip())
                cpu_level, gpu_level = controller.manual(cpu_percent, gpu_percent)
                print_result(
                    "Manual levels set: CPU {0}% (level {1}), GPU {2}% (level {3}).".format(
                        cpu_percent, cpu_level, gpu_percent, gpu_level
                    )
                )
            elif choice == "3":
                controller.maximum_speed()
                print_result("Maximum fan mode requested.", ANSI_YELLOW)
            elif choice == "4":
                print_panel("FAN STATUS", ["Reading BIOS fan state and EC RPM registers..."], ANSI_YELLOW)
                controller.status()
                print_panel(
                    "SYSTEM TELEMETRY",
                    format_telemetry(read_system_telemetry(), read_gpu_telemetry()).splitlines(),
                    ANSI_CYAN,
                )
            elif choice in ("q", "quit", "exit"):
                return 0
            else:
                print_result("Choose 1, 2, 3, 4, or Q.", ANSI_RED)
        except (FanCliError, ValueError) as error:
            print_panel("ERROR", [str(error)], ANSI_RED, sys.stderr)
def main(argv=None):
    enable_ansi()
    parser = build_parser()
    args = parser.parse_args(argv)
    if os.name != "nt":
        print("ShitFanControl requires Windows and a supported HP laptop.", file=sys.stderr)
        return 2
    try:
        executable = find_backend()
        minimum, maximum = load_fan_levels(executable)
        if not is_admin():
            print("Administrator approval is required; approve the Windows prompt to continue.")
            sys.stdout.flush()
            relaunch_as_admin()
            return 0
        controller = FanController(executable, minimum, maximum)
        print_banner()
        if args.command is None:
            return interactive_menu(controller)
        if args.command == "status":
            print_panel(
                "FAN STATUS",
                ["Reading BIOS fan state and EC RPM registers..."],
                ANSI_YELLOW,
            )
            controller.status()
            print_panel(
                "SYSTEM TELEMETRY",
                format_telemetry(read_system_telemetry(), read_gpu_telemetry()).splitlines(),
                ANSI_CYAN,
            )
        elif args.command == "auto":
            controller.auto(args.mode)
            print_result("Automatic fan control restored.")
        elif args.command == "max":
            controller.maximum_speed()
            print_result("Maximum fan mode requested.", ANSI_YELLOW)
        elif args.command == "manual":
            cpu_level, gpu_level = controller.manual(args.cpu, args.gpu)
            print_result(
                "Manual levels set: CPU {0}% (level {1}), GPU {2}% (level {3}).".format(
                    args.cpu, cpu_level, args.gpu, gpu_level
                )
            )
        return 0
    except FanCliError as error:
        print_panel("ERROR", [str(error)], ANSI_RED, sys.stderr)
        return 1
if __name__ == "__main__":
    raise SystemExit(main())
