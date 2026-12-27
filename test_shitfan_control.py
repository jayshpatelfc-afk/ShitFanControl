import unittest
from pathlib import Path
import sys
from tempfile import TemporaryDirectory
from types import SimpleNamespace
from unittest.mock import patch
from shitfan_control import (
    FanCliError,
    FanController,
    find_backend,
    format_telemetry,
    load_fan_levels,
    parse_gpu_telemetry,
    parse_ec_rpm,
    parse_bios_temperature,
    percent_to_level,
    render_panel,
    render_cyberpunk_dashboard,
    read_live_snapshot,
    read_system_telemetry,
    run_dashboard_action,
    main,
)
class FanCliTests(unittest.TestCase):
    def test_backend_output_with_invalid_utf8_does_not_crash(self):
        controller = FanController(Path(sys.executable), 20, 55)
        output = controller.read_raw(
            "-c",
            "import sys; sys.stdout.buffer.write(b'RPM1 0xb0 = 22\\xf8\\n')",
        )
        self.assertIn("RPM1 0xb0 = 22", output)
        self.assertEqual(parse_ec_rpm(output), [22, None])
    def test_running_without_command_opens_live_dashboard(self):
        with patch("shitfan_control.is_admin", return_value=True), \
             patch("shitfan_control.find_backend", return_value=Path("backend.exe")), \
             patch("shitfan_control.load_fan_levels", return_value=(20, 55)), \
             patch("shitfan_control.print_banner"), \
             patch("shitfan_control.live_dashboard", return_value=0) as dashboard, \
             patch("shitfan_control.interactive_menu") as menu:
            self.assertEqual(main([]), 0)
        dashboard.assert_called_once()
        menu.assert_not_called()
    def test_manual_percentages_map_to_configured_bios_levels(self):
        self.assertEqual(percent_to_level(1, 20, 55), 20)
        self.assertEqual(percent_to_level(36, 20, 55), 32)
        self.assertEqual(percent_to_level(100, 20, 55), 55)
    def test_rejects_percentage_outside_one_to_one_hundred(self):
        for value in (0, 101):
            with self.subTest(value=value):
                with self.assertRaises(FanCliError):
                    percent_to_level(value, 20, 55)
    def test_manual_sets_levels_after_disabling_max_mode(self):
        calls = []
        def runner(command, **kwargs):
            calls.append(command)
            return SimpleNamespace(returncode=0)
        controller = FanController(Path("OmenMon.exe"), 20, 55, runner=runner)
        self.assertEqual(controller.manual(70, 50), (44, 37))
        self.assertEqual(
            calls[0][1:],
            ["-Bios", "FanMax=false", "FanLevel=44,37"],
        )
    def test_control_commands_capture_backend_output(self):
        calls = []
        def runner(command, **kwargs):
            calls.append(kwargs)
            return SimpleNamespace(returncode=0, stdout="ok", stderr="")
        controller = FanController(Path("OmenMon.exe"), 20, 55, runner=runner)
        controller.maximum_speed()
        self.assertTrue(calls[0]["capture_output"])
        self.assertTrue(calls[0]["text"])
    def test_live_manual_hotkey_applies_cpu_and_gpu_levels(self):
        controller = FanController(Path("OmenMon.exe"), 20, 55)
        with patch("builtins.input", side_effect=["70", "50"]), \
             patch.object(controller, "manual", return_value=(44, 37)) as manual:
            notice = run_dashboard_action("m", controller)
        manual.assert_called_once_with(70, 50)
        self.assertIn("CPU 44, GPU 37", notice)
    def test_auto_resets_overrides_and_selects_requested_profile(self):
        calls = []
        def runner(command, **kwargs):
            calls.append(command)
            return SimpleNamespace(returncode=0)
        controller = FanController(Path("OmenMon.exe"), 20, 55, runner=runner)
        controller.auto("Performance")
        self.assertEqual(
            calls[0][1:],
            [
                "-Bios",
                "FanMax=false",
                "FanLevel=255,255",
                "FanMode=Performance",
            ],
        )
    def test_status_reads_bios_fan_state_and_ec_rpm_registers(self):
        calls = []
        def runner(command, **kwargs):
            calls.append(command)
            return SimpleNamespace(returncode=0)
        controller = FanController(Path("OmenMon.exe"), 20, 55, runner=runner)
        controller.status()
        self.assertEqual(
            [call[1:] for call in calls],
            [
                ["-Bios", "FanCount", "FanType", "FanLevel", "FanMax"],
                ["-Ec", "HPCM", "RPM0(2)", "RPM2(2)"],
            ],
        )
    def test_reads_fan_limits_from_backend_xml(self):
        with TemporaryDirectory() as directory:
            executable = Path(directory) / "OmenMon.exe"
            (Path(directory) / "OmenMon.xml").write_text(
                "<Config><Settings><FanLevelMin>24</FanLevelMin>"
                "<FanLevelMax>60</FanLevelMax></Settings></Config>",
                encoding="utf-8",
            )
            self.assertEqual(load_fan_levels(executable), (24, 60))
    def test_finds_unmodified_omenmon_release_backend(self):
        with TemporaryDirectory() as directory:
            app_dir = Path(directory)
            backend = app_dir / "Bin" / "OmenMon.exe"
            backend.parent.mkdir()
            backend.touch()
            with patch("shitfan_control.APP_DIR", app_dir):
                self.assertEqual(find_backend(), backend)
class TelemetryTests(unittest.TestCase):
    def test_live_snapshot_batches_backend_and_includes_all_sensor_sources(self):
        class FakeController:
            def __init__(self):
                self.calls = []
            def read_raw(self, *operations):
                self.calls.append(operations)
                return (
                    "Temperature: 69\n"
                    "Fan Count: 2\n"
                    "Fan #1 Type: CPU\n"
                    "Fan #2 Type: GPU\n"
                    "Fan #1 Level: 40\n"
                    "Fan #2 Level: 35\n"
                    "Maximum Fan Speed: No\n"
                    "RPM1 0xb0 = 2705\n"
                    "RPM2 0xb1 = 0\n"
                )
        controller = FakeController()
        system = {
            "Model": "HP Victus",
            "CpuName": "Ryzen",
            "CpuLoadPercent": 8,
            "ThermalZones": [{"Name": "TZ0", "Celsius": 50}],
        }
        with patch("shitfan_control.read_system_telemetry", return_value=system), \
             patch(
                 "shitfan_control.read_gpu_telemetry",
                 return_value=[["RTX", "48.5", "0", "N/A", "7.0"]],
             ):
            snapshot = read_live_snapshot(controller)
        self.assertEqual(len(controller.calls), 1)
        self.assertIn("-Bios", controller.calls[0])
        self.assertIn("-Ec", controller.calls[0])
        self.assertEqual(snapshot["rpm"], [2705, 0])
        self.assertEqual(snapshot["fan_levels"], [40, 35])
        self.assertEqual(snapshot["cpu_name"], "Ryzen")
        self.assertEqual(snapshot["gpu_name"], "RTX")
        self.assertEqual(snapshot["gpu_power"], "7.0")
    def test_parses_both_ec_fan_rpm_registers(self):
        output = (
            "RPM1 0xb0 = 0b00010110 = 22\n"
            "RPM2 0xb1 = 0b001110100111 = 935\n"
        )
        self.assertEqual(parse_ec_rpm(output), [22, 935])
    def test_parses_bios_temperature_output(self):
        self.assertEqual(
            parse_bios_temperature("Temperature: 0x36 = 54"),
            54,
        )
    def test_cyberpunk_dashboard_contains_live_fans_and_temperatures(self):
        dashboard = render_cyberpunk_dashboard(
            {
                "model": "Victus by HP",
                "rpm": [1200, 980],
                "cpu_temp": 54,
                "gpu_temp": "43.57",
                "cpu_load": 4,
                "gpu_load": 0,
                "cpu_name": "Ryzen 7",
                "gpu_name": "RTX 4060",
                "fan_count": 2,
                "fan_type": ["CPU", "GPU"],
                "fan_levels": [40, 35],
                "fan_max": "No",
                "gpu_fan": "N/A",
                "gpu_power": "7.1",
                "acpi_zones": [{"Name": "TZ0", "Celsius": 51}],
            },
            frame=1,
        )
        self.assertIn("SHITFAN // NEXUS CONTROL", dashboard)
        self.assertIn("1,200 RPM", dashboard)
        self.assertIn("980 RPM", dashboard)
        self.assertIn("54 C", dashboard)
        self.assertIn("43.57 C", dashboard)
        self.assertIn("BIOS LEVEL  40", dashboard)
        self.assertIn("GPU POWER", dashboard)
        self.assertIn("ACPI ZONE 1", dashboard)
        self.assertIn("[ M ] MANUAL", dashboard)
        self.assertEqual(len({len(line) for line in dashboard.splitlines()}), 1)
    def test_parses_gpu_values_and_not_available_fields(self):
        self.assertEqual(
            parse_gpu_telemetry(
                "NVIDIA GeForce RTX 4060 Laptop GPU, 39.02, 0, [N/A], 7.15\n"
            ),
            [["NVIDIA GeForce RTX 4060 Laptop GPU", "39.02", "0", "[N/A]", "7.15"]],
        )
    def test_rejects_gpu_output_with_unexpected_columns(self):
        with self.assertRaises(FanCliError):
            parse_gpu_telemetry("GPU name, 39.02\n")
    def test_report_shows_missing_sensor_data_explicitly(self):
        report = format_telemetry(
            {
                "Model": "Victus by HP Gaming Laptop",
                "CpuName": "AMD Ryzen 7",
                "CpuLoadPercent": 12,
                "ThermalZones": [],
            },
            [["NVIDIA RTX 4060", "39", "0", "[N/A]", "7.1"]],
        )
        self.assertIn("ACPI TEMP   : Not exposed", report)
        self.assertIn("FAN Not reported", report)
    def test_panel_wraps_long_values_to_a_consistent_width(self):
        panel = render_panel(
            "TELEMETRY",
            ["GPU: " + ("RTX 4060 Laptop GPU " * 3)],
            width=34,
        )
        lines = panel.splitlines()
        self.assertTrue(all(len(line) == len(lines[0]) for line in lines))
        self.assertIn("TELEMETRY", panel)
        self.assertIn("RTX 4060", panel)
    def test_system_query_surfaces_powershell_errors(self):
        def runner(*args, **kwargs):
            return SimpleNamespace(returncode=1, stderr="WMI unavailable", stdout="")
        with self.assertRaisesRegex(FanCliError, "WMI unavailable"):
            read_system_telemetry(runner=runner)
if __name__ == "__main__":
    unittest.main()
