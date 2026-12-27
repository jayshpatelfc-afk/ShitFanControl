using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using OmenMon.Hardware.Ec;
using OmenMon.Library;
namespace OmenMon.AppCli {
    public static partial class CliOp {
        public struct EcMonData {
            public bool Show;
            public List<byte> Values;
        }
#region Embedded Controller Information Retrieval
        private static void EcGet(string registerString) {
            bool isWord = registerString.EndsWith("(2)") ? true : false;
            string registerStringParsed = isWord ? registerString.Split('(')[0] : registerString;
            byte register = 0xFF;
            bool registerSet = false;
            try {
                register = (byte) Enum.Parse(typeof(EmbeddedControllerData.Register), registerStringParsed);
                registerSet = true;
            } catch { }
            if(!registerSet && !Conv.GetByte(registerStringParsed, out register))
                App.Error("ErrNeedRegisterRead|DataSyntaxReg|DataSyntaxOrTwo");
            else {
                if(isWord)
                    EcGetWord(register);
                else
                    EcGetByte(register);
            }
        }
        private static void EcGetByte(byte register) {
            byte b = Hw.EcGetByte(register);
            Cli.PrintEcResult(false, false, register, b);
        }
        private static void EcGetWord(byte register) {
            ushort w = Hw.EcGetWord(register);
            Cli.PrintEcResult(false, true, register, w);
        }
        private static void EcGetTable() {
            Cli.PrintColor((ConsoleColor) Cli.Color.TableHeader, "0x _0 _1 _2 _3 _4 _5 _6 _7 _8 _9 _a _b _c _d _e _f" + Environment.NewLine);
            for(int high = 0; high <= 0xF0; high += 0x10) {
                Cli.PrintColor((ConsoleColor) Cli.Color.TableHeader, Convert.ToString(high >> 4, 16) + "_ ");
                for(int low = 0; low <= 0xF; low++) {
                    byte b = Hw.EcGetByte((byte) (high | low));
                    Cli.PrintValueHexColor(b);
                    Console.Write(" ");
                }
                Console.WriteLine();
            }
        }
#endregion
#region Embedded Controller Assignment Operations
        private static void EcSet(string registerString, string valueString) {
            bool isWord = registerString.EndsWith("(2)") ? true : false;
            string registerStringParsed = isWord ? registerString.Split('(')[0] : registerString;
            byte register = 0xFF;
            bool registerSet = false;
            try {
                register = (byte) Enum.Parse(typeof(EmbeddedControllerData.Register), registerStringParsed);
                registerSet = true;
            } catch { }
            if(!registerSet && !Conv.GetByte(registerStringParsed, out register))
                App.Error("ErrNeedRegisterWrite|DataSyntaxReg|DataSyntaxOrTwo");
            else {
                if(isWord) {
                    ushort value;
                    if(Conv.GetWord(valueString, out value))
                        EcSetWord(register, value);
                    else
                        App.Error("ErrNeedValueWord|DataSyntaxWord");
                } else {
                    byte value;
                    if(Conv.GetByte(valueString, out value))
                        EcSetByte(register, value);
                    else
                        App.Error("ErrNeedValueByte|DataSyntaxByte");
                }
            }
        }
        private static void EcSetByte(byte register, byte value) {
            Cli.PrintEcResult(true, false, register, value);
            Hw.EcSetByte(register, value);
        }
        private static void EcSetWord(byte register, ushort value) {
            Cli.PrintEcResult(true, true, register, value);
            Hw.EcSetWord(register, value);
        }
#endregion
#region Embedded Controller Monitoring
        private static void EcMon(string filename = null) {
            ConsoleColor originalColor = Console.ForegroundColor;
            var data = new EcMonData[byte.MaxValue];
            Console.CancelKeyPress += (sender, eventArgs) => {
                IsStop = true;
                if(filename != null)
                    SaveEcReport(data, filename);
                Console.ForegroundColor = originalColor;
                Hw.Ec.Close();
                App.Exit();
            };
            for(int register = 0; register < data.Length; register++) {
                data[register].Values = new List<byte>();
                data[register].Values.Add(Hw.EcGetByte((byte) register));
            }
            while(!IsStop) {
                for(int register = 0; register < data.Length; register++)
                if(!IsStop) {
                    byte value = Hw.EcGetByte((byte) register);
                    data[register].Values.Add(value);
                    if(value != data[register].Values[0])
                        data[register].Show = true;
                }
                Cli.PrintEcReport(data);
                Thread.Sleep(Config.EcMonInterval);
            }
        }
        private static void SaveEcReport(EcMonData[] data, string filename) {
            try {
                var report = new StringBuilder();
                report.Append("#\\Reg  ");
                for(int register = 0; register < data.Length; register++) {
                    if(!data[register].Show)
                        continue;
                    report.Append(Conv.GetString((byte) register, 2, 16));
                    report.Append(" ");
                }
                report.Remove(report.Length - 1, 1);
                report.AppendLine();
                for(int row = 0; row < data[0].Values.Count; row++) {
                    report.Append(Conv.GetString((ushort) row, 5, 10));
                    report.Append("  ");
                    for(int register = 0; register < data.Length; register++) {
                        if(!data[register].Show)
                            continue;
                        report.Append(Conv.GetString(data[register].Values[row], 2, 16));
                        report.Append(" ");
                    }
                    report.AppendLine();
                }
                File.WriteAllText(filename, report.ToString());
            } catch {
                App.Error("ErrFileSave");
            }
        }
#endregion
    }
}
