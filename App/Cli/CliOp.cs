using System;
using OmenMon.AppCli;
using OmenMon.Hardware.Bios;
using OmenMon.Hardware.Ec;
using OmenMon.Hardware.Platform;
using OmenMon.Library;
namespace OmenMon.AppCli {
    public static partial class CliOp {
        internal static volatile bool IsStop;
        public static void Loop(string[] args) {
            int i = -1;
            while(++i < args.Length)
            switch(args[i].ToLower()) {
                case "-bios":
                    Hw.BiosInit();
                    if(++i == args.Length || args[i].StartsWith("-")) {
                        Loop(new string[] {
                            "-Bios",
                            "BornDate", "System", "Gpu", "GpuMode", "Adapter",
                            "HasOverclock", "HasMemoryOverclock", "HasUndervolt",
                            "KbdType", "HasBacklight", "Backlight", "Color", "Anim",
                            "FanCount", "FanMax", "FanType", "FanLevel", "FanTable", "Temp", "Throttling"});
                    } else {
                        Cli.PrintContext(Config.Locale.Get(Config.L_CLI_BIOS), "-Bios");
                        do {
                            if(args[i].Contains("=")) {
#region BIOS Assignment Operations
                                string[] opArgs = args[i].Split('=');
                                switch(opArgs[0].ToLower()) {
                                    case "anim":
                                        BiosSetStruct(Config.Locale.Get(Config.L_CLI_BIOS + "Anim"), opArgs[1], Hw.Bios.SetAnimTable);
                                        break;
                                    case "backlight":
                                        BiosSet(Config.Locale.Get(Config.L_CLI_BIOS + "Backlight"), opArgs[1], Hw.Bios.SetBacklight);
                                        break;
                                    case "color":
                                        BiosSetStruct(Config.Locale.Get(Config.L_CLI_BIOS + "Color"), opArgs[1], Hw.Bios.SetColorTable);
                                        break;
                                    case "cpu:pl1":
                                        BiosSet<byte>(Config.Locale.Get(Config.L_CLI_BIOS + "CpuPowerLimit1"), opArgs[1], Hw.Bios.SetCpuPower1, Config.Locale.Get(Config.L_UNIT + "Power"));
                                        break;
                                    case "cpu:pl4":
                                        BiosSet<byte>(Config.Locale.Get(Config.L_CLI_BIOS + "CpuPowerLimit4"), opArgs[1], Hw.Bios.SetCpuPower4, Config.Locale.Get(Config.L_UNIT + "Power"));
                                        break;
                                    case "cpu:plgpu":
                                        BiosSet<byte>(Config.Locale.Get(Config.L_CLI_BIOS + "CpuPowerLimitWithGpu"), opArgs[1], Hw.Bios.SetCpuPowerWithGpu, Config.Locale.Get(Config.L_UNIT + "Power"));
                                        break;
                                    case "fanlevel":
                                        BiosSetFanLevel<BiosData.FanType>(Config.Locale.Get(Config.L_CLI_BIOS + "FanLevelN"), opArgs[1], Hw.Bios.SetFanLevel);
                                        break;
                                    case "fanmax":
                                        BiosSet(Config.Locale.Get(Config.L_CLI_BIOS + "FanMax"), opArgs[1], Hw.Bios.SetMaxFan);
                                        break;
                                    case "fanmode":
                                        BiosSet<BiosData.FanMode>(Config.Locale.Get(Config.L_CLI_BIOS + "FanMode"), opArgs[1], Hw.Bios.SetFanMode, "ErrNeedValueFanMode|DataSyntaxFanMode");
                                        break;
                                    case "fantable":
                                        BiosSetStruct(Config.Locale.Get(Config.L_CLI_BIOS + "FanTable"), opArgs[1], Hw.Bios.SetFanTable);
                                        break;
                                    case "gpu":
                                        BiosSetStruct(Config.Locale.Get(Config.L_CLI_BIOS + "GpuPower"), opArgs[1], Hw.Bios.SetGpuPower);
                                        break;
                                    case "gpumode":
                                        BiosSet<BiosData.GpuMode>(Config.Locale.Get(Config.L_CLI_BIOS + "GpuMode"), opArgs[1], Hw.Bios.SetGpuMode, "ErrNeedValueGpuMode|DataSyntaxGpuMode");
                                        break;
                                    case "idle":
                                        BiosSet(Config.Locale.Get(Config.L_CLI_BIOS + "Idle"), opArgs[1], Hw.Bios.SetIdle);
                                        break;
                                    case "xmp":
                                        BiosSet(Config.Locale.Get(Config.L_CLI_BIOS + "Xmp"), opArgs[1], Hw.Bios.SetMemoryXmp);
                                        break;
                                    default:
                                        App.Error("ErrArgUnknown");
                                        goto showUsage;
                            }
#endregion
                            } else {
#region BIOS Information Retrieval
                                switch(args[i].ToLower()) {
                                    case "adapter":
                                        BiosGet<BiosData.AdapterStatus>(Config.Locale.Get(Config.L_CLI_BIOS + "Adapter"), Hw.Bios.GetAdapter);
                                        break;
                                    case "anim":
                                        BiosGetStruct<BiosData.AnimTable>(Config.Locale.Get(Config.L_CLI_BIOS + "Anim"), Hw.Bios.GetAnimTable);
                                        break;
                                    case "backlight":
                                        BiosGet<BiosData.Backlight>(Config.Locale.Get(Config.L_CLI_BIOS + "Backlight"), Hw.Bios.GetBacklight);
                                        break;
                                    case "borndate":
                                        BiosGet(Config.Locale.Get(Config.L_CLI_BIOS + "BornDate"), Hw.Bios.GetBornDate, Config.Locale.Get(Config.L_CLI_BIOS + "BornDateNote"));
                                        break;
                                    case "color":
                                        BiosGetStruct<BiosData.ColorTable>(Config.Locale.Get(Config.L_CLI_BIOS + "Color"), Hw.Bios.GetColorTable);
                                        break;
                                    case "fancount":
                                        BiosGet(Config.Locale.Get(Config.L_CLI_BIOS + "FanCount"), Hw.Bios.GetFanCount);
                                        break;
                                    case "fanlevel":
                                        BiosGetFanLevel<BiosData.FanType>(Config.Locale.Get(Config.L_CLI_BIOS + "FanLevelN"), Hw.Bios.GetFanLevel);
                                        break;
                                    case "fanmax":
                                        BiosGet(Config.Locale.Get(Config.L_CLI_BIOS + "FanMax"), Hw.Bios.GetMaxFan);
                                        break;
                                    case "fantable":
                                        BiosGetStruct<BiosData.FanTable>(Config.Locale.Get(Config.L_CLI_BIOS + "FanTable"), Hw.Bios.GetFanTable);
                                        break;
                                    case "fantype":
                                        BiosGetFanType(Config.Locale.Get(Config.L_CLI_BIOS + "FanType"), Config.Locale.Get(Config.L_CLI_BIOS + "FanTypeN"), Hw.Bios.GetFanType);
                                        break;
                                    case "gpu":
                                        BiosGetStruct<BiosData.GpuPowerData>(Config.Locale.Get(Config.L_CLI_BIOS + "GpuPower"), Hw.Bios.GetGpuPower);
                                        break;
                                    case "gpumode":
                                        BiosGet<BiosData.GpuMode>(Config.Locale.Get(Config.L_CLI_BIOS + "GpuMode"), Hw.Bios.GetGpuMode);
                                        break;
                                    case "hasbacklight":
                                        BiosGet(Config.Locale.Get(Config.L_CLI_BIOS + "HasBacklight"), Hw.Bios.HasBacklight);
                                        break;
                                    case "hasmemoryoverclock":
                                        BiosGet(Config.Locale.Get(Config.L_CLI_BIOS + "HasMemoryOverclock"), Hw.Bios.HasMemoryOverclock);
                                        break;
                                    case "hasoverclock":
                                        BiosGet(Config.Locale.Get(Config.L_CLI_BIOS + "HasOverclock"), Hw.Bios.HasOverclock);
                                        break;
                                    case "hasundervolt":
                                        BiosGet(Config.Locale.Get(Config.L_CLI_BIOS + "HasUndervolt"), Hw.Bios.HasUndervoltBios);
                                        break;
                                    case "kbdtype":
                                        BiosGet<BiosData.KbdType>(Config.Locale.Get(Config.L_CLI_BIOS + "KbdType"), Hw.Bios.GetKbdType);
                                        break;
                                    case "system":
                                        BiosGetStruct<BiosData.SystemData>(Config.Locale.Get(Config.L_CLI_BIOS + "System"), Hw.Bios.GetSystem);
                                        break;
                                    case "temp":
                                        BiosGet(Config.Locale.Get(Config.L_CLI_BIOS + "Temp"), Hw.Bios.GetTemperature, Config.Locale.Get(Config.L_UNIT + "Temperature"));
                                        break;
                                    case "throttling":
                                        BiosGet<BiosData.Throttling>(Config.Locale.Get(Config.L_CLI_BIOS + "Throttling"), Hw.Bios.GetThrottling);
                                        break;
                                    default:
                                        App.Error("ErrArgUnknown");
                                        goto showUsage;
                                }
#endregion
                            }
                        } while(++i < args.Length && !args[i].StartsWith("-"));
                    }
                    i--;
                    break;
#region Embedded Controller
                case "-ec":
                    Cli.PrintContext(Config.Locale.Get(Config.L_CLI_EC), "-Ec");
                    Hw.EcInit();
                    if(++i == args.Length || args[i].StartsWith("-"))
                        EcGetTable();
                    else do {
                        if(args[i].Contains("=")) {
                            string[] opArgs = args[i].Split('=');
                            EcSet(opArgs[0], opArgs[1]);
                        } else {
                            EcGet(args[i]);
                        }
                    } while(++i < args.Length && !args[i].StartsWith("-"));
                    i--;
                    break;
                case "-ecmon":
                    Cli.PrintContext(Config.Locale.Get(Config.L_CLI_EC + "Mon"), "-EcMon");
                    Hw.EcInit();
                    string filename = null;
                    if(++i < args.Length && !args[i].StartsWith("-"))
                        filename = args[i];
                    else
                        i--;
                    EcMon(filename);
                    break;
#endregion
#region Fan Control Program
                case "-prog":
                    Cli.PrintContext(Config.Locale.Get(Config.L_CLI_PROG), "-Prog");
                    if(++i == args.Length || args[i].StartsWith("-"))
                        ProgList();
                    else {
                        ProgRun(args[i++]);
                    }
                    --i;
                    break;
#endregion
                case "-task":
                    if(++i == args.Length || args[i].StartsWith("-")) {
                        Loop(new string[] {
                            "-Task",
                            "Gui", "Key", "Mux"});
                    } else {
                        Cli.PrintContext(Config.Locale.Get(Config.L_CLI_TASK), "-Task");
                        do {
                            if(args[i].Contains("=")) {
#region Task Management
                                string[] opArgs = args[i].Split('=');
                                switch(opArgs[0].ToLower()) {
                                    case "gui":
                                        TaskSet(Config.TaskId.Gui, opArgs[1]);
                                        break;
                                    case "key":
                                        TaskSet(Config.TaskId.Key, opArgs[1]);
                                        break;
                                    case "mux":
                                        TaskSet(Config.TaskId.Mux, opArgs[1]);
                                        break;
                                    default:
                                        App.Error("ErrArgUnknown");
                                        goto showUsage;
                                }
#endregion
                            } else {
#region Task Status
                                switch(args[i].ToLower()) {
                                    case "gui":
                                        TaskGet(Config.TaskId.Gui);
                                        break;
                                    case "key":
                                        TaskGet(Config.TaskId.Key);
                                        break;
                                    case "mux":
                                        TaskGet(Config.TaskId.Mux);
                                        break;
                                    default:
                                        App.Error("ErrArgUnknown");
                                        goto showUsage;
                                }
#endregion
                            }
                        } while(++i < args.Length && !args[i].StartsWith("-"));
                    }
                    i--;
                    break;
                case "-h":
                case "-?":
                case "-help":
                case "--help":
                case "-usage":
                case "--usage":
                    Cli.PrintContext(Config.Locale.Get(Config.L_CLI + "Usage"));
                    goto showUsage;
                default:
                    App.Error("ErrArgUnknown");
                    goto showUsage;
            }
            return;
            showUsage:
            Cli.PrintUsage();
        }
    }
}
