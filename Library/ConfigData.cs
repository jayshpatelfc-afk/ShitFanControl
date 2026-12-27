using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using OmenMon.Hardware.Bios;
using OmenMon.Hardware.Ec;
using OmenMon.Hardware.Platform;
using OmenMon.Library.Locale;
namespace OmenMon.Library {
    public static partial class Config {
        public static string AppFile = Process.GetCurrentProcess().MainModule.FileName;
        public static string AppName = typeof(App).Assembly.GetName().Name;
        public static string AppVersion = Application.ProductVersion;
        public static int AppProcessId = Process.GetCurrentProcess().Id;
        public const string AppHomepageLink = "https://omenmon.github.io/";
        public static bool AutoConfig = false;
        public static bool AutoStartup = false;
        public static bool BiosErrorReporting = true;
        public static SortedDictionary<string, BiosData.ColorTable> ColorPreset =
            new SortedDictionary<string, BiosData.ColorTable>() {
                ["DefaultOem"] = new BiosData.ColorTable("0F84FA:710FFA:F9350F:FAAC0F"),
                ["DefaultApp"] = new BiosData.ColorTable("0080FF:00FF00:00FF00:FFFFFF") };
        public const string ColorPresetDefaultPrefix = "Default";
        public const int DpiSizeAdjFactorX = 10;
        public const int DpiSizeAdjFactorY = 33;
        public static int EcMonInterval  = 1000;
        public static int EcMutexTimeout =  200;
        public static int EcFailLimit  = 15;
        public static int EcRetryLimit =  3;
        public static int EcWaitLimit  = 30;
        public static string EnvVarSelfName = AppName;
        public const string EnvVarSelfValueGui = "Quiet";
        public const string EnvVarSelfValueKey = "Key";
        public const string EnvVarSysRoot = "SystemRoot";
        public enum ExitStatus : int {
            NoError     = 0,
            ErrorBios   = 1,
            ErrorEc     = 2,
            ErrorLocale = 3,
            ErrorTask   = 4
        }
        public static bool FanCountdownExtendAlways = false;
        public static int FanCountdownExtendInterval = 120;
        public static int FanCountdownExtendThreshold = 5;
        public static int FanLevelMax = 55;
        public static int FanLevelMin = 20;
        public static bool FanLevelNeedManual = false;
        public static bool FanLevelUseEc = false;
        public static List<string> FanModesSticky = new List<string> { "Default", "Performance", "Cool" };
        public static SortedList<string, FanProgramData> FanProgram =
            new SortedList<string, FanProgramData>();
        public static string FanProgramDefault;
        public static string FanProgramDefaultAlt;
        public static bool FanProgramModeCheckFirst = false;
        public static bool FanProgramSuspend = true;
        public static string FilePath = "";
        public const string FormatFanSpeed = "N0";
        public static string GpuPowerDefault = "Maximum";
        public static int GpuPowerSetInterval = 200;
        public const int GuiColorCoolDark = unchecked((int) 0xFF8804FF);
        public const int GuiColorCoolLite = unchecked((int) 0xFF03EF9B);
        public const int GuiColorWarmDark = unchecked((int) 0xFFFF0802);
        public const int GuiColorWarmLite = unchecked((int) 0xFFAC02FF);
        public const int GuiColorTextBlue = unchecked((int) 0xFF4182C9);
        public const int GuiColorTextTeal = unchecked((int) 0xFF0C9D7A);
        public static int GuiColorKbdBacklightOff = System.Drawing.SystemColors.Control.ToArgb();
        public static int[] GuiColorKbdZoneOrig = new int[4] {
            unchecked((int) 0xFF444444),
            unchecked((int) 0xFF888888),
            unchecked((int) 0xFFCCCCCC),
            unchecked((int) 0xFFFFFFFF)};
        public static int[] GuiColorPickerCustom = new int[16] {
            0x000000, 0x000000, 0xFFFFFF, 0x0FF760, 0x35CF00, 0xE7E53A, 0xD5A126, 0xFF1A06,
            0x000000, 0x000000, 0xFFFFFF, 0x05E0FD, 0x0660FE, 0x1B0DF9, 0x8000FF, 0xE71A9C };
        public static bool GuiCloseWindowExit = false;
        public static bool GuiDpiChangeResize = false;
        public static bool GuiDynamicIcon = false;
        public static bool GuiDynamicIconHasBackground = false;
        public const float GuiDynamicIconFontSizeRatio = 0.71875f;
        public const byte GuiDynamicIconUpscaleRatio = 2;
        public const int GuiFigureFontSize = 23;
        public const string GuiMessageId = "WM_OMENMON_FOCUS";
        public const int GuiProgressBarInset = 2;
        public static bool GuiStayOnTop = false;
        public static int GuiSysInfoFontSize = 0;
        public const int GuiTimerInterval = 1000;
        public static int GuiTipDuration = 30000;
        public static bool KeyCustomActionEnabled = false;
        public static string KeyCustomActionExecCmd = "";
        public static string KeyCustomActionExecArgs = "";
        public static bool KeyCustomActionMinimized = false;
        public static bool KeyToggleFanProgram = false;
        public static bool KeyToggleFanProgramCycleAll = true;
        public static bool KeyToggleFanProgramShowGuiFirst = true;
        public static bool KeyToggleFanProgramSilent = false;
        public const string L_CLI = "Cli";
        public const string L_CLI_BIOS = "CliBios";
        public const string L_CLI_EC = "CliEc";
        public const string L_CLI_PROG = "CliProg";
        public const string L_CLI_TASK = "CliTask";
        public const string L_DATATYPE_NAME = "DataType";
        public const string L_DATATYPE_SYNTAX = "DataSyntax";
        public const string L_GUI = "Gui";
        public const string L_GUI_ABOUT = "GuiAbout";
        public const string L_GUI_MAIN = "GuiMain";
        public const string L_GUI_MENU = "GuiMenu";
        public const string L_GUI_TIP = "GuiTip";
        public const string L_PROG = "Prog";
        public const string L_UNIT = "Unit";
        public const string LS_CUSTOM_FONT = "_CustomFont";
        public static string LockNameMux = AppName + "-Mux";
        public const string LockPathEc = "Global\\Access_EC";
        public const string LockPathCli = "Global\\OmenMonCli";
        public const string LockPathGui = "Global\\OmenMonGui";
        public const int MaxBelievableFanSpeedPercentOverMax = 10;
        public const int MaxBelievablePercent = 100;
        public const int MaxBelievableTemperature = 99;
        public const string NvDisplayContainerService = "NVDisplay.ContainerLocalSystem";
        public static string PathTemp = Environment.GetEnvironmentVariable("TEMP");
        public static string OnlyOnceFileExt = ".txt";
        public static string OnlyOncePath = PathTemp;
        public static int PresetRefreshRateHigh = 165;
        public static int PresetRefreshRateLow = 60;
        public const string RegHiveMachine = "HKEY_LOCAL_MACHINE";
        public const string RegMuxKey = "SYSTEM\\CurrentControlSet\\Services\\nvlddmkm\\Global\\NvHybrid\\Persistence\\ACE";
        public const string RegMuxValue = "InternalMuxState";
        public const string RegShellKey = "SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Winlogon";
        public const string RegShellValue = "Shell";
        public const string SysInfoRtfPreHeader = "{\\rtf1\\ansi\\ansicpg1252\\deff0";
        public static string SysInfoRtfHeader = SysInfoRtfPreHeader +
            "{\\colortbl;"
            + Conv.GetColorStringRtf(SystemColors.GrayText.ToArgb())
            + Conv.GetColorStringRtf(0)
            + Conv.GetColorStringRtf(GuiColorTextTeal)
            + Conv.GetColorStringRtf(GuiColorWarmDark)
            + Conv.GetColorStringRtf(GuiColorTextBlue)
            + Conv.GetColorStringRtf(GuiColorWarmLite)
            + "}";
        public const string SysInfoRtfFooter = " }";
        public const string TaskFolder = "\\";
        public static string TaskRunPath = Environment.GetEnvironmentVariable(EnvVarSysRoot) + "\\System32\\schtasks.exe";
        public const string TaskRunArgs = "/run /tn ";
        public struct TemperatureSensorData {
            public byte Register;
            public PlatformData.LinkType Source;
            public bool Use;
            public TemperatureSensorData(
                PlatformData.LinkType source,
                byte register = 0,
                bool use = true) {
                if(source == PlatformData.LinkType.EmbeddedController
                    && register == 0)
                    throw new ArgumentOutOfRangeException();
                this.Source = source;
                this.Register = register;
                this.Use = use;
            }
            public TemperatureSensorData(
                PlatformData.LinkType source,
                bool use = true) : this(source, 0, use) { }
        }
        public static Dictionary<string, TemperatureSensorData> TemperatureSensor =
            new Dictionary<string, TemperatureSensorData> {
                ["CPUT"] = new TemperatureSensorData(
                    PlatformData.LinkType.EmbeddedController,
                    (byte) EmbeddedControllerData.Register.CPUT),
                ["GPTM"] = new TemperatureSensorData(
                    PlatformData.LinkType.EmbeddedController,
                    (byte) EmbeddedControllerData.Register.GPTM),
                ["BIOS"] = new TemperatureSensorData(
                    PlatformData.LinkType.WmiBios, false),
                ["RTMP"] = new TemperatureSensorData(
                    PlatformData.LinkType.EmbeddedController,
                    (byte) EmbeddedControllerData.Register.RTMP),
                ["TMP1"] = new TemperatureSensorData(
                    PlatformData.LinkType.EmbeddedController,
                    (byte) EmbeddedControllerData.Register.TMP1),
                ["TNT2"] = new TemperatureSensorData(
                    PlatformData.LinkType.EmbeddedController,
                    (byte) EmbeddedControllerData.Register.TNT2),
                ["TNT3"] = new TemperatureSensorData(
                    PlatformData.LinkType.EmbeddedController,
                    (byte) EmbeddedControllerData.Register.TNT3),
                ["TNT4"] = new TemperatureSensorData(
                    PlatformData.LinkType.EmbeddedController,
                    (byte) EmbeddedControllerData.Register.TNT4),
                ["TNT5"] = new TemperatureSensorData(
                    PlatformData.LinkType.EmbeddedController,
                    (byte) EmbeddedControllerData.Register.TNT5) };
        public const int TemperatureSensorMax = 9;
        public const string TimestampFormat = "HH:mm:ss";
        public enum TaskId {
            Gui,
            Key,
            Mux
        }
        public static Dictionary<TaskId, string[]> Task =
            new Dictionary<TaskId, string[]>() {
                [TaskId.Gui] = new string[] { AppName, "-Run Gui" },
                [TaskId.Key] = new string[] { AppName + " Key", "-Run Key", "root\\wmi", "SELECT * FROM hpqBEvnt WHERE eventData = 8613 AND eventId = 29" },
                [TaskId.Mux] = new string[] { AppName + " Mux", "-Run Mux", "root\\default", "SELECT * FROM RegistryValueChangeEvent WHERE Hive = \"" + RegHiveMachine + "\" AND KeyPath = \"" + RegMuxKey + "\" AND ValueName = \"" + RegMuxValue + "\"" }
        };
        public static int UpdateIconInterval = 3;
        public static int UpdateMonitorInterval = 3;
        public static int UpdateProgramInterval = 15;
        public const int WaitToStopProcess = 1000;
        public const int WaitToStopService = 500;
        public const string WmiEventSuffixConsumer = "Consumer";
        public const string WmiEventSuffixFilter = "Filter";
        public const string WmiQueryLang = "WQL";
        private const string XmlElementColorPresets = "ColorPresets";
        private const string XmlElementColorPreset = "Preset";
        private const string XmlElementFanPrograms = "FanPrograms";
        private const string XmlElementFanProgram = "Program";
        private const string XmlElementFanProgramMode = "FanMode";
        private const string XmlElementFanProgramPower = "GpuPower";
        private const string XmlElementFanProgramLevel = "Level";
        private const string XmlElementFanProgramLevelCpu = "Cpu";
        private const string XmlElementFanProgramLevelGpu = "Gpu";
        private const string XmlElementTemperature = "Temperature";
        private const string XmlElementTemperatureSensor = "Sensor";
        private const string XmlAttrColorPresetName = "Name";
        private const string XmlAttrFanProgramName = "Name";
        private const string XmlAttrFanProgramLevelTemperature = "Temperature";
        private const string XmlAttrTemperatureSensorName = "Name";
        private const string XmlAttrTemperatureSensorSource = "Source";
        private const string XmlAttrTemperatureSensorSourceValueBios = "BIOS";
        private const string XmlAttrTemperatureSensorSourceValueEc = "EC";
        private const string XmlAttrTemperatureSensorUse = "Use";
        private const string XmlElementConfig = "Config";
        private const string XmlElementKeyCustomAction = "KeyCustomAction";
        private static string XmlPrefix = AppName + "/" + XmlElementConfig + "/";
        private static string XmlPrefixColorPresets = XmlPrefix + XmlElementColorPresets + "/";
        private static string XmlPrefixColorPreset = XmlPrefixColorPresets + XmlElementColorPreset;
        private static string XmlPrefixFanPrograms = XmlPrefix + XmlElementFanPrograms + "/";
        private static string XmlPrefixFanProgram = XmlPrefixFanPrograms + XmlElementFanProgram;
        private static string XmlPrefixKeyCustomAction = XmlPrefix + XmlElementKeyCustomAction + "/";
        private static string XmlPrefixTemperature = XmlPrefix + XmlElementTemperature + "/";
        private static string XmlPrefixTemperatureSensor = XmlPrefixTemperature + XmlElementTemperatureSensor;
        private const bool XmlSaveBom = false;
        private const string XmlSaveBoolFalse = "false";
        private const string XmlSaveBoolTrue = "true";
        private const string XmlSaveIndent = "    ";
        private static string XmlTemplate = "<?xml version=\"1.0\" encoding=\"utf-8\"?>" + Environment.NewLine + "<OmenMon/>";
    }
}
