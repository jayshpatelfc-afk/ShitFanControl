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
import re
import time
from datetime import datetime
from concurrent.futures import ThreadPoolExecutor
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
                capture_output=True,
                text=True,
                encoding="utf-8",
                errors="replace",
                timeout=60,
                check=False,
            )
        except (OSError, subprocess.TimeoutExpired) as error:
            raise FanCliError("The OmenMon hardware backend could not run: " + str(error))
        if result.returncode != 0:
            output = (getattr(result, "stderr", "") or
                      getattr(result, "stdout", "") or "").strip()
            detail = " " + output if output else ""
            raise FanCliError(
                "The hardware backend returned exit code {0}. "
                "Check administrator access and hardware support.{1}".format(
                    result.returncode, detail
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
    def read_raw(self, *operations):
        try:
            result = self.runner(
                [str(self.executable)] + list(operations),
                cwd=str(self.executable.parent),
                capture_output=True,
                text=True,
                encoding="utf-8",
                errors="replace",
                timeout=60,
                check=False,
            )
        except (OSError, subprocess.TimeoutExpired) as error:
            raise FanCliError("The OmenMon hardware backend could not run: " + str(error))
        if result.returncode != 0:
            raise FanCliError(
                "The hardware backend returned exit code {0}. "
                "Check administrator access and hardware support.".format(result.returncode)
            )
        return ((getattr(result, "stdout", "") or "") + "\n" +
                (getattr(result, "stderr", "") or "")).strip()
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
            encoding="utf-8",
            errors="replace",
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
            encoding="utf-8",
            errors="replace",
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
def parse_ec_rpm(output):
    rpms = [None, None]
    for line in (output or "").splitlines():
        line = line.strip()
        register = None
        if re.search(r"(?i)\bRPM0\b|\bRPM1\b", line):
            register = 0
        elif re.search(r"(?i)\bRPM2\b|\bRPM3\b", line):
            register = 1
        if register is None:
            continue
        values = [int(value) for value in re.findall(r"(?<![A-Za-z])\d+(?![A-Za-z])", line)]
        if values:
            rpms[register] = values[-1]
    return rpms
def parse_bios_temperature(output):
    return parse_bios_number(output, r"\bTemperature\b")
def parse_bios_value(output, label_pattern):
    for line in (output or "").splitlines():
        if re.search(label_pattern, line, re.IGNORECASE):
            return line.rsplit(":", 1)[-1].strip()
    return None
def parse_bios_number(output, label_pattern):
    value = parse_bios_value(output, label_pattern)
    if value is None:
        return None
    numbers = re.findall(r"(?<![A-Za-z])\d+(?![A-Za-z])", value)
    return int(numbers[-1]) if numbers else None
def parse_bios_fan_data(output):
    return {
        "count": parse_bios_number(output, r"\bFan Count\b"),
        "type": [
            parse_bios_value(output, r"\bFan #?1 Type\b"),
            parse_bios_value(output, r"\bFan #?2 Type\b"),
        ],
        "levels": [
            parse_bios_number(output, r"\bFan #?1 Level\b"),
            parse_bios_number(output, r"\bFan #?2 Level\b"),
        ],
        "maximum": parse_bios_value(output, r"\bMaximum Fan Speed\b"),
    }
def read_live_snapshot(controller):
    snapshot = {
        "rpm": [None, None],
        "fan_count": None,
        "fan_type": [None, None],
        "fan_levels": [None, None],
        "fan_max": None,
        "cpu_temp": None,
        "gpu_temp": None,
        "gpu_load": None,
        "gpu_fan": None,
        "gpu_power": None,
        "cpu_load": None,
        "model": "Not reported",
        "cpu_name": "Not reported",
        "gpu_name": "Not reported",
        "acpi_zones": [],
        "issues": [],
    }
    with ThreadPoolExecutor(max_workers=3) as executor:
        sources = {
            "backend": executor.submit(
                controller.read_raw,
                "-Bios", "Temp", "FanCount", "FanType", "FanLevel", "FanMax",
                "-Ec", "HPCM", "RPM1(2)", "RPM2(2)",
            ),
            "system": executor.submit(read_system_telemetry),
            "gpu": executor.submit(read_gpu_telemetry),
        }
        try:
            backend_output = sources["backend"].result()
            snapshot["cpu_temp"] = parse_bios_temperature(backend_output)
            snapshot["rpm"] = parse_ec_rpm(backend_output)
            fan_data = parse_bios_fan_data(backend_output)
            snapshot["fan_count"] = fan_data["count"]
            snapshot["fan_type"] = fan_data["type"]
            snapshot["fan_levels"] = fan_data["levels"]
            snapshot["fan_max"] = fan_data["maximum"]
        except FanCliError as error:
            snapshot["issues"].append(str(error))
        try:
            system = sources["system"].result()
            snapshot["model"] = system.get("Model") or "Not reported"
            snapshot["cpu_name"] = system.get("CpuName") or "Not reported"
            snapshot["cpu_load"] = system.get("CpuLoadPercent")
            snapshot["acpi_zones"] = system.get("ThermalZones") or []
            if snapshot["cpu_temp"] is None and snapshot["acpi_zones"]:
                snapshot["cpu_temp"] = snapshot["acpi_zones"][0].get("Celsius")
        except FanCliError as error:
            snapshot["issues"].append(str(error))
        try:
            gpus = sources["gpu"].result()
            if gpus:
                (
                    snapshot["gpu_name"],
                    snapshot["gpu_temp"],
                    snapshot["gpu_load"],
                    snapshot["gpu_fan"],
                    snapshot["gpu_power"],
                ) = gpus[0]
            elif gpus is None:
                snapshot["gpu_name"] = "NVIDIA telemetry unavailable"
        except FanCliError as error:
            snapshot["issues"].append(str(error))
    return snapshot
def _temperature_color(value):
    try:
        temperature = float(value)
    except (TypeError, ValueError):
        return ANSI_CYAN
    if temperature >= 85:
        return ANSI_RED
    if temperature >= 70:
        return ANSI_YELLOW
    return ANSI_GREEN
def _meter(value, maximum, width=18):
    try:
        ratio = max(0.0, min(1.0, float(value) / float(maximum)))
    except (TypeError, ValueError, ZeroDivisionError):
        ratio = 0.0
    filled = int(round(ratio * width))
    return "[" + "#" * filled + "-" * (width - filled) + "]"
def fan_frame(index, rpm):
    frames = ("  \\ | /  ", " -- O -- ", "  / | \\  ", " -- O -- ")
    if rpm is None:
        return "[ NO DATA ]"
    if rpm == 0:
        return "[ STANDBY ]"
    return frames[index % len(frames)]
def _dashboard_row(text, width):
    content_width = width - 4
    content = str(text)[:content_width].ljust(content_width)
    return "| " + content + " |"
def _dashboard_columns(left, right, width):
    content_width = width - 4
    left_width = (content_width - 3) // 2
    right_width = content_width - left_width - 3
    return _dashboard_row(
        str(left)[:left_width].ljust(left_width)
        + "   "
        + str(right)[:right_width].ljust(right_width),
        width,
    )
def render_cyberpunk_dashboard(snapshot, frame=0, width=None):
    rpm1 = snapshot.get("rpm", [None, None])[0]
    rpm2 = snapshot.get("rpm", [None, None])[1]
    cpu_temp = snapshot.get("cpu_temp")
    gpu_temp = snapshot.get("gpu_temp")
    cpu_load = snapshot.get("cpu_load")
    gpu_load = snapshot.get("gpu_load")
    rpm1_text = "OFFLINE" if rpm1 is None else "{0:,} RPM".format(rpm1)
    rpm2_text = "OFFLINE" if rpm2 is None else "{0:,} RPM".format(rpm2)
    cpu_temp_text = "N/A" if cpu_temp is None else str(cpu_temp) + " C"
    gpu_temp_text = "N/A" if gpu_temp is None else str(gpu_temp) + " C"
    cpu_load_text = "N/A" if cpu_load is None else str(cpu_load) + "%"
    gpu_load_text = "N/A" if gpu_load is None else str(gpu_load) + "%"
    gpu_fan = _with_unit(snapshot.get("gpu_fan"), "%")
    gpu_power = _with_unit(snapshot.get("gpu_power"), " W")
    fan_levels = snapshot.get("fan_levels", [None, None])
    fan_types = snapshot.get("fan_type", [None, None])
    fan_count = snapshot.get("fan_count")
    fan_max = snapshot.get("fan_max") or "N/A"
    timestamp = datetime.now().strftime("%Y-%m-%d // %H:%M:%S")
    terminal_width = width or shutil.get_terminal_size((100, 30)).columns
    panel_width = max(60, min(94, terminal_width - 8))
    content_width = panel_width - 4
    column_width = (content_width - 3) // 2
    meter_width = max(8, min(18, column_width - 23))
    border = "+" + "=" * (panel_width - 2) + "+"
    divider = "+" + "-" * (panel_width - 2) + "+"
    model = str(snapshot.get("model", "Not reported"))
    if len(model) > 40:
        model = model[:37] + "..."
    cpu_name = str(snapshot.get("cpu_name", "Not reported"))[:column_width - 10]
    gpu_name = str(snapshot.get("gpu_name", "Not reported"))[:column_width - 10]
    zones = snapshot.get("acpi_zones") or []
    issues = snapshot.get("issues") or []
    notice = snapshot.get("notice")
    fan_type1 = str(fan_types[0] or "FAN 1").upper()
    fan_type2 = str(fan_types[1] or "FAN 2").upper()
    fan_level1 = "N/A" if fan_levels[0] is None else str(fan_levels[0])
    fan_level2 = "N/A" if fan_levels[1] is None else str(fan_levels[1])
    lines = [
        border,
        _dashboard_row(
            "SHITFAN // NEXUS CONTROL     //     THERMAL MATRIX".center(content_width),
            panel_width,
        ),
        _dashboard_row("LIVE HARDWARE TELEMETRY     //     FAN CONTROL INTERFACE", panel_width),
        _dashboard_row("", panel_width),
        _dashboard_columns("NODE  " + model, "CLOCK  " + timestamp, panel_width),
        _dashboard_columns("CPU  " + cpu_name, "FAN COUNT  " + str(fan_count or "N/A"), panel_width),
        _dashboard_columns("GPU  " + gpu_name, "MAX FAN  " + str(fan_max), panel_width),
        divider,
        _dashboard_columns(fan_type1 + " COOLING ARRAY", fan_type2 + " COOLING ARRAY", panel_width),
        _dashboard_columns(fan_frame(frame, rpm1), fan_frame(frame + 1, rpm2), panel_width),
        _dashboard_columns(rpm1_text, rpm2_text, panel_width),
        _dashboard_columns(
            "RPM " + _meter(rpm1, 6000, meter_width),
            "RPM " + _meter(rpm2, 6000, meter_width),
            panel_width,
        ),
        _dashboard_columns("BIOS LEVEL  " + fan_level1, "BIOS LEVEL  " + fan_level2, panel_width),
        divider,
        _dashboard_columns(
            "CPU TEMP  " + cpu_temp_text,
            "CPU LOAD  " + cpu_load_text,
            panel_width,
        ),
        _dashboard_columns(
            _meter(cpu_temp, 100, meter_width),
            _meter(cpu_load, 100, meter_width),
            panel_width,
        ),
        _dashboard_columns(
            "GPU TEMP  " + gpu_temp_text,
            "GPU LOAD  " + gpu_load_text,
            panel_width,
        ),
        _dashboard_columns(
            _meter(gpu_temp, 100, meter_width),
            _meter(gpu_load, 100, meter_width),
            panel_width,
        ),
        _dashboard_columns("GPU FAN SPEED  " + gpu_fan, "GPU POWER  " + gpu_power, panel_width),
        divider,
    ]
    if zones:
        for index, zone in enumerate(zones, 1):
            lines.append(_dashboard_row(
                "ACPI ZONE {0}  {1}: {2} C".format(
                    index,
                    zone.get("Name") or "ACPI thermal zone",
                    zone.get("Celsius", "N/A"),
                ),
                panel_width,
            ))
    else:
        lines.append(_dashboard_row("ACPI TEMPERATURE  NOT EXPOSED BY THIS SYSTEM", panel_width))
    if notice:
        lines.append(_dashboard_row("ACTION  " + str(notice), panel_width))
    if issues:
        lines.append(_dashboard_row("TELEMETRY WARNING  " + str(issues[0]), panel_width))
    lines.extend([
        divider,
        _dashboard_row("[ A ] AUTO   [ M ] MANUAL   [ S ] MAX FAN   [ R ] REFRESH   [ Q ] QUIT", panel_width),
        _dashboard_row("Manual fan levels: 1-100% BIOS scale  //  refresh target: 0.5 sec", panel_width),
        border,
    ])
    return "\n".join(lines)
def style_cyberpunk_dashboard(dashboard, snapshot):
    styled = []
    for line in dashboard.splitlines():
        visible_line = line.lstrip()
        if visible_line.startswith("+"):
            accent = ANSI_CYAN
        elif "SHITFAN // NEXUS" in visible_line or "[ Q ]" in visible_line:
            accent = ANSI_MAGENTA
        elif "LIVE HARDWARE" in visible_line or "COOLING ARRAY" in visible_line:
            accent = ANSI_CYAN
        elif "CPU TEMP" in visible_line:
            accent = _temperature_color(snapshot.get("cpu_temp"))
        elif "GPU TEMP" in visible_line:
            accent = _temperature_color(snapshot.get("gpu_temp"))
        elif "RPM " in visible_line or "STANDBY" in visible_line or "NO DATA" in visible_line:
            accent = ANSI_GREEN if "STANDBY" not in visible_line and "NO DATA" not in visible_line else ANSI_YELLOW
        else:
            accent = ANSI_CYAN
        styled.append(color(line, accent))
    return "\n".join(styled)
def place_dashboard(dashboard):
    terminal = shutil.get_terminal_size((100, 30))
    lines = dashboard.splitlines()
    widest = max((len(line) for line in lines), default=0)
    horizontal_margin = max(0, (terminal.columns - widest) // 2)
    vertical_margin = max(0, (terminal.lines - len(lines)) // 2)
    prefix = " " * horizontal_margin
    return "\n" * vertical_margin + "\n".join(prefix + line for line in lines)
def run_dashboard_action(key, controller):
    if key == "m":
        cpu_percent = int(input("CPU fan level [1-100%]: ").strip())
        gpu_percent = int(input("GPU fan level [1-100%]: ").strip())
        cpu_level, gpu_level = controller.manual(cpu_percent, gpu_percent)
        return "Manual applied - CPU {0}, GPU {1}".format(cpu_level, gpu_level)
    if key == "a":
        mode = input("BIOS profile [Default/Performance/Cool]: ").strip()
        controller.auto(mode or "Default")
        return "Automatic profile restored."
    if key == "s":
        controller.maximum_speed()
        return "Maximum fan mode requested."
    if key == "r":
        return "Telemetry refreshed."
    return None
def live_dashboard(controller, interval=0.5):
    frame = 0
    notice = None
    try:
        import msvcrt
    except ImportError:
        msvcrt = None
    try:
        while True:
            refresh_started = time.monotonic()
            snapshot = read_live_snapshot(controller)
            snapshot["notice"] = notice
            dashboard = render_cyberpunk_dashboard(snapshot, frame)
            dashboard = place_dashboard(dashboard)
            dashboard = style_cyberpunk_dashboard(dashboard, snapshot)
            print("\033[2J\033[H" + dashboard, end="", flush=True)
            if msvcrt is not None and msvcrt.kbhit():
                key = msvcrt.getwch().lower()
                if key == "q":
                    break
                try:
                    notice = run_dashboard_action(key, controller) or notice
                except (FanCliError, ValueError) as error:
                    notice = "Control error: " + str(error)
            remaining = interval - (time.monotonic() - refresh_started)
            if remaining > 0:
                time.sleep(remaining)
            frame += 1
    except KeyboardInterrupt:
        pass
    finally:
        print("\033[0m\033[2J\033[H", end="", flush=True)
    return 0
def build_parser():
    parser = argparse.ArgumentParser(
        prog="shitfan_control.py",
        description="Control supported HP laptop fans and view available telemetry.",
        formatter_class=argparse.RawDescriptionHelpFormatter,
        epilog=(
            "Examples:\n"
            "  python shitfan_control.py\n"
            "  python shitfan_control.py status\n"
            "  python shitfan_control.py menu\n"
            "  python shitfan_control.py auto --mode Performance\n"
            "  python shitfan_control.py manual --cpu 70 --gpu 65\n\n"
            "Fan percentages map to configured BIOS levels, not guaranteed PWM duty. "
            "Fan-off is disabled."
        ),
    )
    commands = parser.add_subparsers(dest="command", title="commands")
    commands.add_parser("status", help="show fan state, RPM registers, and telemetry")
    commands.add_parser("menu", help="open the interactive fan control menu")
    live_parser = commands.add_parser("live", help="open animated cyberpunk live telemetry dashboard")
    live_parser.add_argument(
        "--interval",
        type=float,
        default=0.5,
        metavar="SECONDS",
        help="dashboard refresh interval in seconds (default: 0.5)",
    )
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
    launch_target = (
        Path(sys.executable).resolve()
        if getattr(sys, "frozen", False)
        else Path(__file__).resolve()
    )
    launch_parameters = (
        sys.argv[1:]
        if getattr(sys, "frozen", False)
        else [str(launch_target)] + sys.argv[1:]
    )
    parameters = subprocess.list2cmdline(launch_parameters)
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
                live_dashboard(controller)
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
            return live_dashboard(controller)
        if args.command == "menu":
            return interactive_menu(controller)
        if args.command == "status":
            snapshot = read_live_snapshot(controller)
            dashboard = render_cyberpunk_dashboard(snapshot)
            dashboard = place_dashboard(dashboard)
            print("\033[2J\033[H" + style_cyberpunk_dashboard(dashboard, snapshot), flush=True)
        elif args.command == "live":
            if args.interval < 0.25:
                raise FanCliError("Live dashboard interval must be at least 0.25 seconds.")
            live_dashboard(controller, args.interval)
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
