using System;
using OmenMon.Hardware.Bios;
using OmenMon.Library;
namespace OmenMon.AppCli {
    public static partial class Cli {
#region Output Methods - Context: BIOS
        public static void PrintBiosPrompt(bool isActionSet, string message) {
            PrintAction(isActionSet);
            Console.Write(" ");
            Console.Write(message);
            Console.Write(": ");
        }
        public static void PrintBiosResult(bool isActionSet, string message, bool state) {
            PrintBiosPrompt(isActionSet, message);
            PrintState((bool) state);
            Console.WriteLine();
        }
        public static void PrintBiosResult(bool isActionSet, string message, uint value, string explanation = null, byte bits = 0) {
            PrintBiosPrompt(isActionSet, message);
            PrintValue(value, ValueFlag.Color | ValueFlag.Hex | ValueFlag.Bin | ValueFlag.Dec | ValueFlag.Prefix, bits);
            PrintExplanation(explanation);
            Console.WriteLine();
        }
        public static void PrintBiosResult(bool isActionSet, string message, string value, string explanation = null) {
            PrintBiosPrompt(isActionSet, message);
            PrintColor((ConsoleColor) Color.Emphasis, value);
            PrintExplanation(explanation);
            Console.WriteLine();
        }
        public static void PrintBiosResult(bool isActionSet, string message, BiosData.AnimTable data) {
            PrintBiosPrompt(isActionSet, message);
            Console.WriteLine("");
            PrintValue(Conv.GetByteArray(data));
            Console.WriteLine("");
        }
        public static void PrintBiosResult(bool isActionSet, string message, BiosData.ColorTable data) {
            PrintBiosPrompt(isActionSet, message);
            PrintColor((ConsoleColor) Color.Emphasis, Conv.GetString((uint) (data.ZoneCount + 1), 0, 10));
            Console.Write(" " + Config.Locale.Get(Config.L_CLI_BIOS + "ColorZones") + " - ");
            for(int i = 0; i <= data.ZoneCount; i++) {
                PrintColor((ConsoleColor) Color.Emphasis, Enum.GetName(typeof(BiosData.KbdZone), i));
                Console.Write(": ");
                PrintColor(ConsoleColor.Red, Conv.GetString(data.Zone[i].Red));
                PrintColor(ConsoleColor.Green, Conv.GetString(data.Zone[i].Green));
                PrintColor(ConsoleColor.Blue, Conv.GetString(data.Zone[i].Blue));
                Console.Write(i == data.ZoneCount ? "" : ", ");
            }
            foreach(string key in Config.ColorPreset.Keys) {
                if(data.Zone[0].Value == Config.ColorPreset[key].Zone[0].Value
                    && data.Zone[1].Value == Config.ColorPreset[key].Zone[1].Value
                    && data.Zone[2].Value == Config.ColorPreset[key].Zone[2].Value
                    && data.Zone[3].Value == Config.ColorPreset[key].Zone[3].Value)
                    PrintExplanation(key);
            }
            Console.WriteLine();
        }
        public static void PrintBiosResult(bool isActionSet, string message, BiosData.FanTable data) {
            PrintBiosPrompt(isActionSet, message);
            PrintColor((ConsoleColor) Color.Emphasis, Conv.GetString((uint) (data.FanCount), 0, 10));
            Console.Write(" " + Config.Locale.Get(Config.L_CLI_BIOS + "FanTableFans") + ", ");
            PrintColor((ConsoleColor) Color.Emphasis, Conv.GetString((uint) (data.LevelCount), 0, 10));
            Console.WriteLine(" " + Config.Locale.Get(Config.L_CLI_BIOS + "FanTableLevels"));
            for(int i = 0; i < data.LevelCount; i++)
                Cli.PrintFanTableEntry(i, data.Level[i].Temperature,
                    new byte[] { data.Level[i].Fan1Level, data.Level[i].Fan2Level });
        }
        public static void PrintBiosResult(bool isActionSet, string message, BiosData.GpuPowerData data) {
            PrintBiosResult(isActionSet, Config.Locale.Get(Config.L_CLI_BIOS + "GpuPowerCustomTgp"),
                (byte) data.CustomTgp, Enum.GetName(typeof(BiosData.GpuCustomTgp), data.CustomTgp));
            PrintBiosResult(isActionSet, Config.Locale.Get(Config.L_CLI_BIOS + "GpuPowerPpab"),
                (byte) data.Ppab, Enum.GetName(typeof(BiosData.GpuPpab), data.Ppab));
            PrintBiosResult(isActionSet, Config.Locale.Get(Config.L_CLI_BIOS + "GpuPowerDState"),
                (byte) data.DState, Enum.GetName(typeof(BiosData.GpuDState), data.DState));
            PrintBiosResult(isActionSet, Config.Locale.Get(Config.L_CLI_BIOS + "GpuPowerPeakTemperature"),
                (byte) data.PeakTemperature, Config.Locale.Get(Config.L_UNIT + "Temperature"));
        }
        public static void PrintBiosResult(bool isActionSet, string message, BiosData.SystemData data) {
            PrintBiosPrompt(isActionSet, message);
            PrintValue(Conv.GetByteArray(data, 16));
            PrintExplanation(Config.Locale.Get(Config.L_CLI + "DetailsFollow"));
            Console.WriteLine();
            PrintBiosResult(false, Config.Locale.Get(Config.L_CLI_BIOS + "SystemStatusFlags"),
                (ushort) data.StatusFlags, data.StatusFlags.ToString(), 16);
            PrintBiosResult(false, Config.Locale.Get(Config.L_CLI_BIOS + "SystemUnknown2"),
                data.Unknown2, Config.Locale.Get(Config.L_CLI_BIOS + "SystemUnknown2Note"));
            PrintBiosResult(false, Config.Locale.Get(Config.L_CLI_BIOS + "SystemThermalPolicyVersion"),
                (byte) data.ThermalPolicy, Enum.GetName(typeof(BiosData.ThermalPolicyVersion), data.ThermalPolicy));
            PrintBiosResult(false, Config.Locale.Get(Config.L_CLI_BIOS + "SystemSupportFlags"),
                (byte) data.SupportFlags, data.SupportFlags.ToString());
            PrintBiosResult(false, Config.Locale.Get(Config.L_CLI_BIOS + "SystemDefaultCpuPowerLimit4"),
                data.DefaultCpuPowerLimit4, Config.Locale.Get(Config.L_UNIT + "Power"));
            PrintBiosResult(false, Config.Locale.Get(Config.L_CLI_BIOS + "SystemBiosOc"),
                (byte) data.BiosOc, Enum.GetName(typeof(BiosData.SysBiosOc), data.BiosOc));
            PrintBiosResult(false, Config.Locale.Get(Config.L_CLI_BIOS + "SystemGpuModeSwitch"),
                (byte) data.GpuModeSwitch, data.GpuModeSwitch.ToString());
            PrintBiosResult(false, Config.Locale.Get(Config.L_CLI_BIOS + "SystemDefaultCpuPowerLimitWithGpu"),
                data.DefaultCpuPowerLimitWithGpu, Config.Locale.Get(Config.L_UNIT + "Power") + "] [" + Config.Locale.Get(Config.L_CLI_BIOS + "SystemDefaultCpuPowerLimitWithGpuNote"));
        }
#endregion
    }
}
