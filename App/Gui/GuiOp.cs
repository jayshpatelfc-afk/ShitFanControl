using System;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;
using OmenMon.External;
using OmenMon.Hardware.Bios;
using OmenMon.Hardware.Ec;
using OmenMon.Hardware.Platform;
using OmenMon.Library;
namespace OmenMon.AppGui {
    public class GuiOp {
        internal Platform Platform;
        internal FanProgram Program;
        private GuiTray Context;
        public bool FullPower { get; private set; }
        public GuiOp(GuiTray context) {
            this.Context = context;
            Hw.BiosInit();
            Hw.EcInit();
            this.Platform = new Platform();
            this.Program = new FanProgram(this.Platform, FanProgramCallback);
            this.FullPower = this.Platform.System.IsFullPower();
        }
        public static void About(string title = "", string text = "") {
            (new GuiFormAbout(title, text)).ShowDialog();
        }
        public void AutoConfig() {
            Hw.TaskSet(Config.TaskId.Gui, Config.AutoStartup);
            this.Platform.System.SetGpuPower(
                new BiosData.GpuPowerData(
                    (BiosData.GpuPowerLevel)
                        Enum.Parse(typeof(BiosData.GpuPowerLevel), Config.GpuPowerDefault)));
            if(this.FullPower)
                this.Program.Run(Config.FanProgramDefault);
            else
                this.Program.Run(Config.FanProgramDefaultAlt, true);
            if(Context.FormMain != null && Context.FormMain.Visible)
                Context.FormMain.UpdateFanCtl();
        }
        public void AutoConfigRun() {
            Thread autoConfig = new Thread(this.AutoConfig);
            autoConfig.IsBackground = true;
            autoConfig.Start();
        }
        public void FanProgramCallback(FanProgram.Severity severity, string message) {
            if(severity == FanProgram.Severity.Important)
                Context.ShowBalloonTip(message);
            else if(severity == FanProgram.Severity.Notice) {
                string name = Context.Op.Program.IsAlternate ?
                    Config.Locale.Get(Config.L_PROG + "Alt") + " "
                    + Context.Op.Program.GetName()
                    : Context.Op.Program.GetName();
                if(Context.FormMain != null && Context.FormMain.Visible)
                    Context.FormMain.UpdateSysMsg(
                        message.Replace(
                            Config.Locale.Get(Config.L_PROG + "SubMax"),
                            Conv.RTF_SUB1 + Config.Locale.Get(Config.L_PROG + "SubMax") + Conv.RTF_SUBSUP0)
                        + ": " + name);
                Context.SetNotifyText(
                    Config.Locale.Get(Config.L_PROG) + ": " + name
                    + " @ " + DateTime.Now.ToString(Config.TimestampFormat)
                    + Environment.NewLine + message);
            }
        }
        public void KeyHandler(Gui.MessageParam lastParam) {
            if(Config.KeyToggleFanProgram) {
                if(Config.KeyToggleFanProgramShowGuiFirst &&
                    (Context.FormMain == null || !Context.FormMain.Visible))
                    Context.ShowFormMain();
                else {
                    if(Config.KeyToggleFanProgramCycleAll) {
                        string next = Config.FanProgram.Keys[0];
                        if(this.Program.IsEnabled)
                            try {
                                next = Config.FanProgram.Keys[
                                    Config.FanProgram.IndexOfKey(this.Program.GetName()) + 1];
                            } catch { }
                        this.Program.Run(next);
                    } else {
                        if(this.Program.IsEnabled)
                            this.Program.Terminate();
                        else
                            this.Program.Run(Config.FanProgramDefault);
                        }
                    if(Context.FormMain != null && Context.FormMain.Visible)
                        Context.FormMain.UpdateFanCtl();
                    else if(!Config.KeyToggleFanProgramSilent)
                        this.FanProgramCallback(
                            FanProgram.Severity.Important,
                            this.Program.IsEnabled ?
                                Config.Locale.Get(Config.L_PROG) + ": " + this.Program.GetName()
                                : Config.Locale.Get(Config.L_PROG + "End"));
                }
            } else if(Config.KeyCustomActionEnabled) {
                Process customAction = new Process();
                customAction.StartInfo.FileName = Config.KeyCustomActionExecCmd;
                customAction.StartInfo.Arguments = Config.KeyCustomActionExecArgs;
                customAction.StartInfo.UseShellExecute = false;
                customAction.StartInfo.WindowStyle = Config.KeyCustomActionMinimized ?
                    ProcessWindowStyle.Minimized : ProcessWindowStyle.Normal;
                customAction.Start();
            } else {
                Context.ToggleFormMain();
            }
        }
        public void PowerChange() {
            if(Config.AutoConfig && this.Program.IsEnabled
                && this.FullPower != this.Platform.System.IsFullPower()) {
                this.FullPower = !this.FullPower;
                if(this.FullPower)
                    this.Program.Run(Config.FanProgramDefault);
                else
                    this.Program.Run(Config.FanProgramDefaultAlt, true);
            }
            if(Context.FormMain != null && Context.FormMain.Visible)
               Context.FormMain.UpdateSys();
        }
        public uint SuspendResumeCallback(IntPtr context, uint type, IntPtr setting) {
            if(type == PowrProf.PBT_APMRESUMEAUTOMATIC)
                this.Program.Resume();
            else if(type == PowrProf.PBT_APMSUSPEND)
                this.Program.Suspend();
            return 0;
        }
    }
}
