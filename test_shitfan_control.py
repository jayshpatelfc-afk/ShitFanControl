import unittest
from pathlib import Path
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
    percent_to_level,
    render_panel,
    read_system_telemetry,
)
class FanCliTests(unittest.TestCase):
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
