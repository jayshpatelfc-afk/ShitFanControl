using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using OmenMon.External;
using OmenMon.Hardware.Bios;
using OmenMon.Hardware.Ec;
using OmenMon.Library;
namespace OmenMon.AppCli {
    public static partial class Cli {
        public static bool IsInitialized { get; private set; }
        public static bool IsPowerShell { get; private set; }
        private static ConsoleColor OriginalBackgroundColor;
        private const UInt16 IMAGE_OPTIONAL_HEADER_SUBSYSTEM = 0x00DC;
        private const byte IMAGE_SUBSYSTEM_WINDOWS_GUI = 0x02;
        private const byte IMAGE_SUBSYSTEM_WINDOWS_CUI = 0x03;
        [Flags]
        public enum ValueFlag : byte {
            Bin = 0x01,
            Dec = 0x02,
            Hex = 0x04,
            Color = 0x08,
            Prefix = 0x10
        }
#region Color Settings
        public enum Color : int {
            ActionGet      = (int) ConsoleColor.DarkMagenta,
            ActionSet      = (int) ConsoleColor.Magenta,
            Context        = (int) ConsoleColor.DarkCyan,
            Deemphasis     = (int) ConsoleColor.DarkGray,
            Emphasis       = (int) ConsoleColor.White,
            Error          = (int) ConsoleColor.Red,
            HeaderCaption  = (int) ConsoleColor.DarkMagenta,
            HeaderTitle    = (int) ConsoleColor.Blue,
            HeaderVersion  = (int) ConsoleColor.Magenta,
            StateOff       = (int) ConsoleColor.Red,
            StateOn        = (int) ConsoleColor.Green,
            TableHeader    = (int) ConsoleColor.DarkMagenta,
            Value          = (int) ConsoleColor.Blue,
            ValueBinUnset  = (int) ConsoleColor.DarkCyan,
            ValueEmpty     = (int) ConsoleColor.DarkGray,
            ValueFull      = (int) ConsoleColor.DarkYellow,
            ValueSingleBit = (int) ConsoleColor.DarkRed
        }
#endregion
#region Initialization & Termination Methods
        public static void Initialize() {
            if(!Kernel32.AttachConsole(Kernel32.ATTACH_PARENT_PROCESS))
                Kernel32.AllocConsole();
            else {
                OriginalBackgroundColor = Console.BackgroundColor;
                Console.BackgroundColor = ConsoleColor.Black;
                if(Os.IsConsolePowerShell()) {
                    IsPowerShell = true;
                    Console.Clear();
                } else {
                    Console.Error.Write("\r" + new string(' ', Console.BufferWidth));
                    Console.SetCursorPosition(0, Console.CursorTop == 0 ? 0 : Console.CursorTop - 1);
                    Console.Write("\r" + new string(' ', Console.BufferWidth) + "\r");
                }
            }
            IsInitialized = true;
       }
        public static void Close() {
            if(IsPowerShell)
                try {
                    Console.SetCursorPosition(0,
                        Console.WindowHeight >= Console.BufferHeight ?
                            Console.BufferHeight - 1 : Console.WindowHeight);
                } catch {
                }
            Console.BackgroundColor = OriginalBackgroundColor;
            IsInitialized = false;
            Kernel32.FreeConsole();
        }
        public static void Relaunch(string[] args) {
            byte[] data;
            using(FileStream dataIn = new FileStream(
                Config.AppFile,
                FileMode.Open, FileAccess.Read)) {
                data = new byte[dataIn.Length];
                dataIn.Read(data, 0, data.Length);
            }
            data[IMAGE_OPTIONAL_HEADER_SUBSYSTEM] = IMAGE_SUBSYSTEM_WINDOWS_CUI;
            Assembly ass = Assembly.Load(data);
            MethodInfo m = ass.EntryPoint;
            m.Invoke(null, new[] { args });
        }
        public static void RestorePrompt() {
            if(!Os.IsConsolePowerShell()) {
                Console.CursorTop -= 1;
                User32.SendMessage(
                    Kernel32.GetConsoleWindow(),
                    User32.WM_CHAR,
                    (IntPtr) User32.VK_ENTER,
                    IntPtr.Zero);
            }
        }
#endregion
#region Output Methods - General
        public static void PrintColor(ConsoleColor color, string text) {
            ConsoleColor originalColor = Console.ForegroundColor;
            Console.ForegroundColor = color;
            Console.Write(text);
            Console.ForegroundColor = originalColor;
        }
        public static void PrintValue(byte[] value, ValueFlag flags = ValueFlag.Hex | ValueFlag.Color, byte bits = 8) {
            if(flags.HasFlag(ValueFlag.Hex))
            for(int i = 1; i <= value.Length; i++) {
                if(flags.HasFlag(ValueFlag.Color))
                    PrintValueHexColor(value[i - 1], 8);
                else
                    Console.Write(Conv.GetString(value[i - 1]));
                if(i * 8 % bits == 0 && i != value.Length)
                    Console.Write(" ");
                if(i % 16 == 0 && i != value.Length)
                    Console.WriteLine();
            } else if(flags.HasFlag(ValueFlag.Bin))
            for(int i = 1; i <= value.Length; i++) {
                if(flags.HasFlag(ValueFlag.Color))
                    PrintValueBinColor(value[i - 1], 8);
                else
                    Console.Write(Conv.GetString(value[i - 1], 8, 2));
                if(i * 8 % bits == 0 && i != value.Length)
                    Console.Write(" ");
                if(i % 8 == 0 && i != value.Length)
                    Console.WriteLine();
            }
        }
        public static void PrintValue(uint value, ValueFlag flags = ValueFlag.Hex, byte bits = 0) {
            int bytes = bits == 0 ? value > byte.MaxValue ? value > ushort.MaxValue ? 4 : 2 : 1 : bits / 8;
            bool needSeparator = false;
            if(flags.HasFlag(ValueFlag.Hex)) {
                if(flags.HasFlag(ValueFlag.Prefix))
                    PrintColor((ConsoleColor) Color.Deemphasis, "0x");
                if(flags.HasFlag(ValueFlag.Color))
                    PrintValueHexColor(value, bytes * 8);
                else
                    PrintColor((ConsoleColor) Color.Emphasis, Conv.GetString(value, bytes * 2, 16));
                needSeparator = true;
            }
            if(flags.HasFlag(ValueFlag.Bin)) {
                PrintValueSeparator(ref needSeparator);
                if(flags.HasFlag(ValueFlag.Prefix))
                    PrintColor((ConsoleColor) Color.Deemphasis, "0b");
                if(flags.HasFlag(ValueFlag.Color))
                    PrintValueBinColor(value, bytes * 8);
                else
                    PrintColor((ConsoleColor) Color.Emphasis, Conv.GetString(value, bytes * 8, 2));
                needSeparator = true;
            }
            if(flags.HasFlag(ValueFlag.Dec)) {
                PrintValueSeparator(ref needSeparator);
                PrintColor((ConsoleColor) Color.Emphasis, Conv.GetString(value, 0, 10));
            }
            void PrintValueSeparator(ref bool needSeparator) {
                if(needSeparator) {
                    Console.Write(" = ");
                    needSeparator = false;
                }
            }
        }
        public static void PrintValueBinColor(uint value, int bits = 8) {
            ConsoleColor setColor = Conv.GetBitCount(value) == 1 ?
                (ConsoleColor) Color.ValueSingleBit : (ConsoleColor) Color.Value;
            foreach(char c in Conv.GetString(value, bits, 2)) {
                PrintColor(c == '1' ? setColor : (ConsoleColor) Color.ValueBinUnset, c.ToString());
            }
        }
        public static void PrintValueHexColor(uint value, int bits = 8) {
            ConsoleColor valueColor =
                value != 0 ?
                (value != byte.MaxValue && value != ushort.MaxValue && value != uint.MaxValue) ?
                Conv.GetBitCount(value) == 1 ?
                (ConsoleColor) Color.ValueSingleBit : (ConsoleColor) Color.Value : (ConsoleColor) Color.ValueFull : (ConsoleColor) Color.ValueEmpty;
            PrintColor(valueColor, Conv.GetString(value, bits / 4, 16));
        }
#endregion
#region Output Methods - Application-Specific
        public static void PrintAction(bool isSet = false) {
            if(isSet)
                PrintColor((ConsoleColor) Color.ActionSet, Config.Locale.Get(Config.L_CLI + "ActionSet"));
            else
                PrintColor((ConsoleColor) Color.ActionGet, Config.Locale.Get(Config.L_CLI + "ActionGet"));
        }
        public static void PrintContext(string header, string argument = null) {
            PrintColor((ConsoleColor) Color.Context, header);
            if(argument != null) {
                Console.Write(" (" + argument + ")");
            }
            Console.WriteLine();
        }
        public static void PrintError(string message, Exception e = null) {
            PrintColor((ConsoleColor) Color.Error, message + Environment.NewLine);
            if(e != null) {
                Console.Error.WriteLine(
                    Environment.NewLine +
                    "{0}: {1}" + Environment.NewLine +
                    "{2}", e.Source, e.TargetSite, e.StackTrace);
            }
        }
        public static void PrintExplanation(string explanation = null) {
            if(explanation != null) {
                Console.Write(" [");
                Console.Write(explanation);
                Console.Write("]");
            }
        }
        public static void PrintFanTableEntry(int number, byte temperature, byte[] level) {
            PrintColor((ConsoleColor) Color.Deemphasis, "# ");
            PrintColor((ConsoleColor) Color.Emphasis, Conv.GetString((uint) number, 2, 10));
            Console.Write(": " + Enum.GetName(typeof(BiosData.FanType), 1) + " ");
            PrintColor((ConsoleColor) Color.Emphasis, Conv.GetString((uint) level[0] * 100, 4, 10));
            PrintColor((ConsoleColor) Color.Deemphasis, " " + Config.Locale.Get(Config.L_UNIT + "RotationRate"));
            Console.Write(" " + Enum.GetName(typeof(BiosData.FanType), 2) + " ");
            PrintColor((ConsoleColor) Color.Emphasis, Conv.GetString((uint) level[1] * 100, 4, 10));
            PrintColor((ConsoleColor) Color.Deemphasis, " " + Config.Locale.Get(Config.L_UNIT + "RotationRate"));
            Console.Write(" @ ");
            PrintColor((ConsoleColor) Color.Emphasis, Conv.GetString(temperature, 2, 10));
            PrintColor((ConsoleColor) Color.Deemphasis, " " + Config.Locale.Get(Config.L_UNIT + "Temperature"));
            Console.WriteLine("");
        }
        public static void PrintHeader() {
            PrintColor((ConsoleColor) Color.HeaderTitle, Config.AppName);
            PrintColor((ConsoleColor) Color.HeaderCaption, " " + Config.Locale.Get(Config.L_CLI + "Header") + " ");
            PrintColor((ConsoleColor) Color.HeaderVersion, Config.Locale.Get(Config.L_CLI + "HeaderVersion") + " " + Config.AppVersion);
            string translationCredit = Config.Locale.Get(Config.L_CLI + "Translated");
            if(translationCredit != "")
                Console.Write(Environment.NewLine + Config.Locale.Get(Config.L_CLI + "Translated"));
            Console.WriteLine();
        }
        public static void PrintState(bool isSet = false) {
            if(isSet)
                PrintColor((ConsoleColor) Color.StateOn, Config.Locale.Get(Config.L_CLI + "StateOn"));
            else
                PrintColor((ConsoleColor) Color.StateOff, Config.Locale.Get(Config.L_CLI + "StateOff"));
        }
        public static void PrintUsage() {
            string data =
                "  " + Config.Locale.Get(Config.L_DATATYPE_NAME + "Byte") + ", " + Config.Locale.Get(Config.L_DATATYPE_NAME + "Reg") + ": " + Config.Locale.Get(Config.L_DATATYPE_SYNTAX + "Byte") + Environment.NewLine +
                "  " + Config.Locale.Get(Config.L_DATATYPE_NAME + "ByteArray") + ": " + Config.Locale.Get(Config.L_DATATYPE_SYNTAX + "ByteArray") + ", " +
                Config.Locale.Get(Config.L_DATATYPE_NAME + "Bool") + ": " + Config.Locale.Get(Config.L_DATATYPE_SYNTAX + "Bool") + Environment.NewLine +
                "  " + Config.Locale.Get(Config.L_DATATYPE_NAME + "Color4") + ": " + Config.Locale.Get(Config.L_DATATYPE_SYNTAX + "Color4") + Environment.NewLine +
                "  " + Config.Locale.Get(Config.L_DATATYPE_NAME + "FanLevel") + ": " + Config.Locale.Get(Config.L_DATATYPE_SYNTAX + "FanLevel") + Environment.NewLine +
                "  " + Config.Locale.Get(Config.L_DATATYPE_NAME + "FanMode") + ": " + Config.Locale.Get(Config.L_DATATYPE_SYNTAX + "FanMode") + Environment.NewLine +
                "  " + Config.Locale.Get(Config.L_DATATYPE_NAME + "FanTable") + ": " + Config.Locale.Get(Config.L_DATATYPE_SYNTAX + "FanTable") + Environment.NewLine +
                "  " + Config.Locale.Get(Config.L_DATATYPE_NAME + "GpuMode") + ": " + Config.Locale.Get(Config.L_DATATYPE_SYNTAX + "GpuMode") + Environment.NewLine +
                "  " + Config.Locale.Get(Config.L_DATATYPE_NAME + "GpuPowerLevel") + ": " + Config.Locale.Get(Config.L_DATATYPE_SYNTAX + "GpuPowerLevel") + Environment.NewLine +
                "  " + Config.Locale.Get(Config.L_DATATYPE_NAME + "TName") + ": " + Config.Locale.Get(Config.L_DATATYPE_SYNTAX + "TName") + Environment.NewLine +
                "  " + Config.Locale.Get(Config.L_DATATYPE_NAME + "Word") + ": " + Config.Locale.Get(Config.L_DATATYPE_SYNTAX + "Word") + Environment.NewLine;
            Console.WriteLine(Config.Locale.Get(Config.L_CLI + "UsageText"), Config.AppName, data);
        }
#endregion
    }
}
