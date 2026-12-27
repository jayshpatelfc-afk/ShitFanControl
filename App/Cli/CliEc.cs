using System;
using OmenMon.Hardware.Ec;
using OmenMon.Library;
namespace OmenMon.AppCli {
    public static partial class Cli {
#region Output Methods - Context: Embedded Controller
        public static void PrintEcResult(bool isActionSet, bool isWord, byte register, ushort value) {
            PrintAction(isActionSet);
            Console.Write(" " + Config.Locale.Get(Config.L_CLI_EC + "Register") + " ");
            PrintValue(register, ValueFlag.Hex | ValueFlag.Prefix);
            Console.Write(" ");
            if(isWord)
                Console.Write(Config.Locale.Get(Config.L_CLI_EC + "Word"));
            else
                Console.Write(Config.Locale.Get(Config.L_CLI_EC + "Byte"));
            Console.Write(": ");
            PrintValue(value,
                ValueFlag.Color | ValueFlag.Hex | ValueFlag.Bin | ValueFlag.Dec | ValueFlag.Prefix,
                isWord ? (byte) 16 : (byte) 8);
            if(isWord) {
                Console.Write(" ");
                PrintColor((ConsoleColor) Color.Deemphasis, Config.Locale.Get(Config.L_CLI_EC + "WordNote"));
            }
            string registerName = Enum.GetName(typeof(EmbeddedControllerData.Register), register);
            if(registerName != null) {
                Console.Write(" [");
                Console.Write(registerName);
                Console.Write("]");
            }
            Console.WriteLine();
        }
        public static void PrintEcReport(CliOp.EcMonData[] data) {
            Console.Clear();
            for(int register = 0; register < data.Length; register++) {
                if(!data[register].Show)
                    continue;
                string registerName = Enum.GetName(typeof(EmbeddedControllerData.Register), register);
                Console.Write(registerName != null ? registerName.PadRight(4) + " " : "     ");
                PrintColor((ConsoleColor) Color.Emphasis, Conv.GetString((byte) register, 2) + " ");
                int readStart = 0;
                if(3 * (data[register].Values.Count + 1) > Console.BufferWidth) {
                    readStart = data[register].Values.Count - ((Console.BufferWidth - 10) / 3);
                    PrintColor((ConsoleColor) Color.Deemphasis, "< ");
                }
                byte? lastValue = null;
                for(int readNow = readStart; readNow < data[register].Values.Count; readNow++) {
                    if(data[register].Values[readNow] == lastValue) {
                        PrintColor((ConsoleColor) Color.ValueEmpty, " ..");
                        continue;
                    }
                    lastValue = data[register].Values[readNow];
                    if(readNow > readStart)
                        Console.Write(" ");
                    PrintValueHexColor(data[register].Values[readNow]);
                }
                Console.WriteLine();
            }
        }
#endregion
    }
}
