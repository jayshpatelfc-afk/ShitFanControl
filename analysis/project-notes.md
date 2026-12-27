# Project notes

## What this repository contains

There are two related applications in this repository:

1. **C# hardware-control application** — the primary Windows application,
   compiled by `ShitFanControl.csproj` for 64-bit .NET Framework 4.8. It
   provides the tray/Windows Forms interface, CLI, configuration handling,
   and BIOS/embedded-controller (EC) hardware access.
2. **Python terminal interface** — `shitfan_control.py` provides fan commands,
   an interactive menu, and a live telemetry dashboard. It locates and runs
   the compiled C# application as a subprocess; it is not itself the hardware
   driver/backend.

## Main files and modules

| File or folder | Role |
| --- | --- |
| [`App/App.cs`](../App/App.cs) | Application entry point; initializes configuration and hardware, then selects GUI, CLI, or scheduled-task mode. |
| [`App/Gui/`](../App/Gui/) | Windows Forms tray app, main form, menus, icons, keyboard handling, and GUI actions. |
| [`App/Cli/`](../App/Cli/) | CLI parsing, BIOS/EC commands, fan-program operations, task operations, and output. |
| [`Hardware/Platform.cs`](../Hardware/Platform.cs) | Coordinates platform components and access to system/fan features. |
| [`Hardware/Fan.cs`](../Hardware/Fan.cs), [`Hardware/FanArray.cs`](../Hardware/FanArray.cs) | Fan state and fan collection operations. |
| [`Hardware/FanProgram.cs`](../Hardware/FanProgram.cs) | Applies configured fan levels based on temperature, BIOS fan mode, and GPU power settings. |
| [`Hardware/Bios.cs`](../Hardware/Bios.cs), [`Hardware/BiosCtl.cs`](../Hardware/BiosCtl.cs), [`Hardware/BiosData.cs`](../Hardware/BiosData.cs) | BIOS control and BIOS data/types. |
| [`Hardware/Ec.cs`](../Hardware/Ec.cs), [`Hardware/EcData.cs`](../Hardware/EcData.cs), [`Hardware/EcMutex.cs`](../Hardware/EcMutex.cs) | Embedded Controller access, data, and synchronization. |
| [`Driver/Driver.cs`](../Driver/Driver.cs), [`Driver/Ring0.cs`](../Driver/Ring0.cs) | Low-level driver lifecycle and Ring 0 hardware access. The compressed driver resource is [`Resources/Driver.sys.gz`](../Resources/Driver.sys.gz). |
| [`External/`](../External/) | Windows API interop declarations, including kernel, user, GDI, power, shell, and task-scheduler APIs. |
| [`Library/Hw.cs`](../Library/Hw.cs) | Initializes and closes shared hardware/platform services. |
| [`Library/Config.cs`](../Library/Config.cs), [`Library/ConfigData.cs`](../Library/ConfigData.cs) | Loads and exposes application settings, fan programs, and related configuration data. |
| [`Library/WmiInfo.cs`](../Library/WmiInfo.cs), [`Library/WmiEvent.cs`](../Library/WmiEvent.cs) | WMI-based system information and event handling. |
| [`Library/Locale.cs`](../Library/Locale.cs), [`Library/LocaleData.cs`](../Library/LocaleData.cs) | Localization loading and localized text data. |
| [`ShitFanControl.xml`](../ShitFanControl.xml) | Runtime configuration, including fan limits/programs, temperature sources, and GUI settings. |
| [`ShitFanControl.csproj`](../ShitFanControl.csproj) | C# build definition, source-file list, target framework, references, and NuGet dependencies. |
| [`shitfan_control.py`](../shitfan_control.py) | Python CLI, fan-controller subprocess wrapper, telemetry parsing, and live dashboard. |
| [`test_shitfan_control.py`](../test_shitfan_control.py) | Python unit tests for fan CLI/controller and telemetry parsing. |
| [`make.cmd`](../make.cmd) | Build/test entry points for the C# app and Python CLI. |
| [`ShitFanControl.spec`](../ShitFanControl.spec) | PyInstaller packaging configuration for the Python executable. |

## Domain models / key types

- **C# hardware layer:** `Platform`, `Fan`, `FanArray`, `FanProgram`,
  `BiosData`, and `EcData` represent platform capabilities, fans, configured
  fan behavior, and BIOS/EC values.
- **C# application layer:** `Config` holds loaded settings; `App` selects the
  app mode; `GuiTray`, `GuiFormMain`, `Cli`, and `CliOp` implement the user
  interfaces and operations.
- **Python layer:** `FanController` wraps backend commands; helper functions
  parse fan/BIOS/GPU telemetry and construct dashboard data. The Python side
  does not duplicate the C# low-level hardware implementation.

## Libraries and runtime dependencies

### C# application

- **.NET Framework 4.8**, targeting **x64**; source language version is C# 11
  per `ShitFanControl.csproj`.
- Framework assemblies: `System`, `System.Drawing`, `System.Windows.Forms`,
  `System.Xml`, and `Microsoft.CSharp`.
- NuGet packages: `Microsoft.Management.Infrastructure` 3.0.0 and
  `Microsoft.Management.Infrastructure.Runtime.Win` 3.0.0, used for WMI/CIM
  integration and Windows runtime support.
- `Microsoft.NETFramework.ReferenceAssemblies.net48` 1.0.3 is a private build
  dependency for the .NET Framework reference assemblies.
- Windows APIs are accessed through P/Invoke declarations under `External/`;
  the low-level driver is embedded in the application as a compressed resource.

### Python interface

- Uses Python standard-library modules: `argparse`, `ctypes`, `csv`, `io`,
  `json`, `os`, `pathlib`, `shutil`, `subprocess`, `sys`, `textwrap`, `re`,
  `time`, `datetime`, `concurrent.futures`, and `xml.etree.ElementTree`.
- `msvcrt` is imported conditionally for dashboard keyboard input on Windows.
- There is no Python runtime package dependency declared in this repository.
  `nvidia-smi` is queried when available for GPU telemetry; it is an optional
  external executable, not a Python library.
- PyInstaller is used by the `python-build` command to package the script; it
  is a build-time tool.

## Build and test commands

- `make.cmd build` — build the C# application.
- `make.cmd test` — run the C# executable's CLI test operations.
- `make.cmd python-test` — run `test_shitfan_control.py` with `unittest`.
- `make.cmd python-build` — package `shitfan_control.py` with PyInstaller.

The flow diagram is in [`flowchart.md`](./flowchart.md).
