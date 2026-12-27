using System;
using System.Diagnostics;
using OmenMon.AppGui;
using OmenMon.Library;
namespace OmenMon.AppCli {
    public static partial class CliOp {
#region Task Query
        private static void TaskGet(Config.TaskId task) {
            Cli.PrintTaskResult(false, task, Hw.TaskGet(task));
        }
#endregion
#region Task Execution
        public static void TaskRun(string[] args) {
            Config.TaskId taskId = default(Config.TaskId);
            try {
                taskId = (Config.TaskId) Enum.Parse(typeof(Config.TaskId), args[1]);
            } catch {
                App.Exit(Config.ExitStatus.ErrorTask);
            }
            switch(taskId) {
                case Config.TaskId.Gui:
                case Config.TaskId.Key:
                    if(Process.GetProcessesByName(Config.AppName).Length == 1) {
                        Process gui = new Process();
                        gui.StartInfo.Environment.Add(Config.EnvVarSelfName, taskId == Config.TaskId.Gui ?
                                Config.EnvVarSelfValueGui : Config.EnvVarSelfValueKey);
                        gui.StartInfo.FileName = Config.AppFile;
                        gui.StartInfo.UseShellExecute = false;
                        gui.StartInfo.WindowStyle = taskId == Config.TaskId.Gui ?
                            ProcessWindowStyle.Minimized : ProcessWindowStyle.Normal;
                        gui.Start();
                    }
                    Gui.Initialize();
                    Gui.BroadcastMessage(
                        Gui.MessageId,
                        taskId == Config.TaskId.Gui ?
                            Gui.MessageParam.Gui : Gui.MessageParam.Key);
                    break;
                case Config.TaskId.Mux:
                    if(Hw.NvMuxGetState() == Hw.NvMuxState.Discrete
                        && (new OnlyOnce(Config.LockNameMux)).Check()) {
                        Os.ReloadColorSettings();
                        Os.RestartShell();
                        Os.RestartService(Config.NvDisplayContainerService);
                    }
                    break;
            }
        }
#endregion
#region Task Management
        private static void TaskSet(Config.TaskId task, string value) {
            bool flag;
            if(!Conv.GetBool(value, out flag))
                App.Error("ErrNeedValueBool|DataSyntaxBool");
            else {
                Hw.TaskSet(task, flag);
                Cli.PrintTaskResult(true, task, flag);
            }
        }
#endregion
    }
}
