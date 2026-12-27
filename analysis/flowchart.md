# Project flow chart

```mermaid
flowchart TD
    User([User])
    Python["Optional Python CLI/dashboard<br/>shitfan_control.py"]
    CSharp["C# application entry point<br/>App/App.cs"]
    PythonConfig["Read fan limits from XML<br/>ShitFanControl.xml"]
    Config["Load app settings<br/>Library/Config.cs<br/>ShitFanControl.xml"]
    Init["Initialize hardware services<br/>Library/Hw.cs"]
    Select{"How was the app started?"}
    Gui["Windows Forms tray and GUI<br/>App/Gui/*"]
    Cli["Command-line operations<br/>App/Cli/*"]
    Task["Scheduled task operation<br/>-run"]
    Platform["Platform and fan control<br/>Hardware/Platform.cs<br/>Fan.cs, FanArray.cs, FanProgram.cs"]
    Bios["BIOS access<br/>Hardware/Bios*.cs"]
    Ec["Embedded Controller access<br/>Hardware/Ec*.cs"]
    Driver["Low-level driver access<br/>Driver/Driver.cs, Ring0.cs"]
    Native["Windows APIs and WMI<br/>External/*, Library/Wmi*.cs"]
    Result["Status, telemetry, or fan-control result"]
    Dashboard["Render live terminal dashboard"]

    User -->|Start application directly| CSharp
    User -->|Run Python interface| Python
    Python -->|Find backend executable| PythonConfig
    PythonConfig -->|Read configured fan limits| Python
    Python -->|Require administrator approval| Python
    Python -->|Invoke backend operations as a subprocess| CSharp
    CSharp --> Config --> Init --> Select
    Select -->|No arguments| Gui
    Select -->|Other arguments| Cli
    Select -->|'-run' argument| Task
    Gui --> Platform
    Cli --> Platform
    Task --> Platform
    Platform --> Bios
    Platform --> Ec
    Bios --> Driver
    Ec --> Driver
    Driver --> Native
    Native --> Result
    Result -->|Direct app| Gui
    Result -->|Direct app| Cli
    Result -->|Python backend output| Python
    Python --> Dashboard
    Dashboard --> User
```

The Python interface is optional. It locates the compiled C# executable, sends
its supported command-line operations to that executable, and presents the
returned status/telemetry in a terminal dashboard. The C# application can also
be run directly in its own GUI or CLI modes.
