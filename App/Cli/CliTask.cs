using System;
using OmenMon.Library;
namespace OmenMon.AppCli {
    public static partial class Cli {
#region Output Methods - Context: Task Scheduling
        public static void PrintTaskResult(bool isActionSet, Config.TaskId task, bool state, string extra = "") {
            PrintAction(isActionSet);
            Console.Write(" ");
            string taskName = Enum.GetName(typeof(Config.TaskId), task);
            PrintColor((ConsoleColor) Color.Emphasis, taskName);
            Console.Write(": ");
            Console.Write(Config.Locale.Get(Config.L_CLI_TASK + "" + taskName));
            Console.Write(": ");
            PrintState(state);
            if(extra != "")
                Console.Write(" [" + extra + "]");
            Console.WriteLine();
        }
#endregion
    }
}
