using System;
using System.Diagnostics;
using System.Threading;
using OmenMon.AppGui;
using OmenMon.Hardware.Platform;
using OmenMon.Library;
namespace OmenMon.AppCli {
    public static partial class CliOp {
#region Program List
        private static void ProgList() {
                if(Config.FanProgram.Count == 0)
                    App.Error("ErrProgNone");
            else
                foreach(string name in Config.FanProgram.Keys)
                    Cli.PrintProgList(name);
        }
#endregion
#region Program Run
        public static void ProgRun(string name) {
            string program = name;
            if(!Config.FanProgram.ContainsKey(program)) {
                program = program.Replace('_', ' ');
                if(!Config.FanProgram.ContainsKey(program)) {
                    App.Error("ErrProgName");
                    return;
                    }
            }
            Cli.PrintProgList(program, true);
            ConsoleColor originalColor = Console.ForegroundColor;
            Hw.BiosInit();
            Hw.EcInit();
            FanProgram Program = new FanProgram(new Platform(), Cli.PrintProgMessage);
            Console.CancelKeyPress += (sender, eventArgs) => {
                IsStop = true;
                Program.Terminate();
                Console.ForegroundColor = originalColor;
                App.Exit();
            };
            Program.Run(program);
            int Tick;
            while(!IsStop) {
                Tick = -1;
                while(!IsStop && ++Tick < Config.UpdateProgramInterval) {
                    Cli.PrintColor((ConsoleColor) Cli.Color.Deemphasis, "# ");
                    Cli.PrintColor((ConsoleColor) Cli.Color.Emphasis, Conv.GetString((uint) Tick, 2, 10));
                    Cli.PrintColor((ConsoleColor) Cli.Color.Deemphasis, " / " + Conv.GetString((uint) Config.UpdateProgramInterval, 2, 10));
                    Console.SetCursorPosition(0, Console.CursorTop);
                    Thread.Sleep(Config.GuiTimerInterval);
                }
                Program.Update();
            }
        }
#endregion
    }
}
