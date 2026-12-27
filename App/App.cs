using System;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;
using OmenMon.AppCli;
using OmenMon.AppGui;
using OmenMon.Library;
namespace OmenMon {
    public class App {
        [STAThread]
        public static void Main(string[] args) {
            AppDomain.CurrentDomain.ProcessExit += OnExit;
            Config.Initialize();
            Hw.Initialize();
            try {
                if(args.Length == 0) {
#region GUI (Windows Forms) Mode
                    Gui.Initialize();
                    bool isFirstInstance;
                    using(Mutex mutex = new Mutex(
                        true,
                        Config.LockPathGui,
                        out isFirstInstance)) {
                        if(isFirstInstance) {
                            Application.Run(new GuiTray());
                            mutex.ReleaseMutex();
                        } else {
                            if(Environment.GetEnvironmentVariable(Config.EnvVarSelfName) == null
                                || Environment.GetEnvironmentVariable(Config.EnvVarSelfName).Contains(Config.EnvVarSelfValueGui))
                                Gui.BroadcastMessage(
                                    Gui.MessageId,
                                    Gui.MessageParam.AnotherInstance);
                        }
                    }
#endregion
                } else if(args[0].ToLower() == "-run") {
                    CliOp.TaskRun(args);
                } else {
#region CLI (Console) Mode
                    bool isFirstInstance;
                    using(Mutex mutex = new Mutex(
                        true,
                        Config.LockPathCli,
                        out isFirstInstance)) {
                        if(isFirstInstance) {
                            Cli.Relaunch(args);
                            mutex.ReleaseMutex();
                            Cli.RestorePrompt();
                        } else {
                            Cli.Initialize();
                            Cli.PrintHeader();
                            CliOp.Loop(args);
                        }
                    }
                }
#endregion
            } catch(Exception e) {
                Error("ErrUnexpected|EXCEPTION", e);
            }
        }
#region Error & Exit Handlers
        public static void Error(string messageIds, Exception e = null) {
            if(Cli.IsInitialized)
                Cli.PrintError(Config.GetError(messageIds, e), e);
            else
                Gui.ShowError(Config.GetError(messageIds, e), e);
        }
        public static void Exit(Config.ExitStatus code = Config.ExitStatus.NoError) {
            if(Cli.IsInitialized)
                Cli.RestorePrompt();
            if(GuiTray.Context != null && GuiTray.Context.Notification != null)
                GuiTray.Context.Notification.Visible = false;
            System.Environment.Exit((int) code);
        }
        private static void OnExit(object sender, EventArgs e) {
                if(Hw.IsInitialized)
                    Hw.Close();
                if(Cli.IsInitialized)
                    Cli.Close();
                if(Gui.IsInitialized)
                    Gui.Close();
        }
#endregion
    }
}
