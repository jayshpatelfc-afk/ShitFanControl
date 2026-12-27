using System;
using OmenMon.Hardware.Bios;
using OmenMon.Hardware.Platform;
using OmenMon.Library;
namespace OmenMon.AppCli {
    public static partial class Cli {
#region Output Methods - Context: Program
        public static void PrintProgList(string name, bool isSet = false) {
            PrintAction(isSet);
            Console.Write(" " + Config.Locale.Get(Config.L_CLI_PROG + "Name") + " ");
            PrintColor((ConsoleColor) Color.Emphasis, Config.FanProgram[name].Name);
            Console.Write(" (" + Config.Locale.Get(Config.L_CLI_PROG + "FanMode") + " ");
            PrintColor((ConsoleColor) Color.Emphasis, Enum.GetName(typeof(BiosData.FanMode), Config.FanProgram[name].FanMode));
            Console.Write(", " + Config.Locale.Get(Config.L_CLI_PROG + "GpuPower") + " ");
            PrintColor((ConsoleColor) Color.Emphasis, Enum.GetName(typeof(BiosData.GpuPowerLevel), Config.FanProgram[name].GpuPower));
            Console.Write(")");
            PrintExplanation(Config.Locale.Get(Config.L_CLI + "DetailsFollow"));
            Console.WriteLine();
            int i = 0;
            foreach(byte temperature in Config.FanProgram[name].Level.Keys)
                Cli.PrintFanTableEntry(++i, temperature,
                    Config.FanProgram[name].Level[temperature]);
        }
        public static void PrintProgMessage(FanProgram.Severity severity, string message) {
            if(CliOp.IsStop)
                return;
            PrintAction(false);
            Console.Write(" " + Config.Locale.Get(Config.L_CLI_PROG + "Callback") + ": ");
            PrintColor((ConsoleColor) Color.Emphasis, message);
            PrintColor((ConsoleColor) Color.Deemphasis,
                " [" + Enum.GetName(typeof(FanProgram.Severity), severity)
                + "] @ " + DateTime.Now.ToString(Config.TimestampFormat));
            Console.WriteLine();
        }
#endregion
    }
}
