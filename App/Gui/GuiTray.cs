using System;
using System.Windows.Forms;
using Microsoft.Win32;
using OmenMon.Hardware.Bios;
using OmenMon.Hardware.Ec;
using OmenMon.Library;
namespace OmenMon.AppGui {
    public class GuiTray : ApplicationContext {
#region Data
        internal static GuiTray Context { get; private set; }
        private System.ComponentModel.IContainer Components;
        private IMessageFilter Filter;
        internal GuiFormMain FormMain;
        internal GuiIcon Icon;
        internal GuiMenu Menu;
        internal NotifyIcon Notification;
        internal GuiOp Op;
        private System.Windows.Forms.Timer Timer;
        internal int UpdateIconTick;
        internal int UpdateMonitorTick;
        internal int UpdateProgramTick;
#endregion
#region Construction & Disposal
        public GuiTray () {
            if(Context == null)
                Context = this;
            this.Components = new System.ComponentModel.Container();
            this.Notification = new NotifyIcon(this.Components) {
                ContextMenuStrip = new ContextMenuStrip(Components),
                Icon = OmenMon.Resources.IconTray,
                Text = Config.AppName + " " + Config.AppVersion,
                Visible = true
            };
            this.Op = new GuiOp(Context);
            this.Icon = new GuiIcon(Context);
            Update();
            this.Menu = new GuiMenu(Context);
            this.Notification.ContextMenuStrip.Closing += Menu.EventClosing;
            this.Notification.ContextMenuStrip.ItemClicked += Menu.EventItemClicked;
            this.Notification.ContextMenuStrip.Opening += Menu.EventOpening;
            this.Notification.MouseClick += EventIconMouseClick;
            this.Filter = new GuiFilter(Context);
            Application.AddMessageFilter(this.Filter);
            if(Config.FanProgramSuspend)
                Gui.RegisterSuspendResumeNotification(this.Op.SuspendResumeCallback);
            this.Timer = new System.Windows.Forms.Timer(Components);
            this.Timer.Interval = Config.GuiTimerInterval;
            this.Timer.Tick += EventTimerTick;
            this.Timer.Enabled = true;
            if(Environment.GetEnvironmentVariable(Config.EnvVarSelfName) != null
                && Environment.GetEnvironmentVariable(Config.EnvVarSelfName).Contains(Config.EnvVarSelfValueKey))
                this.Op.KeyHandler(Gui.MessageParam.NoLastParam);
            Environment.SetEnvironmentVariable(Config.EnvVarSelfName, null);
            if(Config.AutoConfig)
                this.Op.AutoConfigRun();
            SystemEvents.PowerModeChanged += EventPowerChange;
        }
        protected override void Dispose(bool isDisposing) {
            if(isDisposing && this.Components != null)
                this.Components.Dispose();
            base.Dispose(isDisposing);
        }
        protected override void ExitThreadCore() {
            if(this.Notification != null)
                this.Notification.Visible = false;
            Application.RemoveMessageFilter(this.Filter);
            this.Filter = null;
            SystemEvents.PowerModeChanged -= EventPowerChange;
            Gui.UnregisterSuspendResumeNotification();
            if(this.Op.Program.IsEnabled)
                this.Op.Program.Terminate();
            base.ExitThreadCore();
        }
#endregion
#region Event Handlers
        private void EventIconMouseClick(object sender, MouseEventArgs e) {
            if(e.Button == MouseButtons.Left)
                ToggleFormMain();
        }
        private void EventPowerChange(object sender, PowerModeChangedEventArgs e) {
            if(e.Mode == PowerModes.StatusChange)
                this.Op.PowerChange();
        }
        private void EventTimerTick(object sender, EventArgs e) {
            Update();
        }
#endregion
#region Visual Methods
        public void BringFocus() {
            ShowBalloonTip(Config.Locale.Get(Config.L_GUI + "AlreadyRunning"));
            ShowFormMain();
        }
        public void SetNotifyText(string text = "") {
            Os.SetNotifyIconText(Context.Notification, text);
        }
        public void ShowBalloonTip(string message, string title = null, ToolTipIcon icon = ToolTipIcon.None) {
            if(Config.GuiTipDuration > 0) {
                this.Notification.BalloonTipIcon = icon;
                this.Notification.BalloonTipText = message;
                this.Notification.BalloonTipClicked += Menu.EventActionShowFormMain;
                if(title != null)
                    this.Notification.BalloonTipTitle = title;
                this.Notification.ShowBalloonTip(Config.GuiTipDuration);
            }
        }
        public void ShowFormMain() {
            if(this.FormMain == null)
                this.FormMain = new GuiFormMain();
            if(!this.FormMain.Visible) {
                Gui.ShowToFront(this.FormMain.Handle);
                this.FormMain.Show();
                }
            this.FormMain.TopMost = true;
            this.FormMain.Activate();
            this.FormMain.TopMost = Config.GuiStayOnTop;
        }
        public void ToggleFormMain() {
                if(this.FormMain == null || !this.FormMain.Visible)
                    ShowFormMain();
                else
                    this.FormMain.Hide();
        }
#endregion
        public void Update() {
            if(this.UpdateIconTick >= Config.UpdateIconInterval)
                this.UpdateIconTick = 0;
            if(this.UpdateMonitorTick >= Config.UpdateMonitorInterval)
                this.UpdateMonitorTick = 0;
            if(this.UpdateProgramTick >= Config.UpdateProgramInterval)
                this.UpdateProgramTick = 0;
            if(this.UpdateProgramTick++ == 0) {
                if(this.Op.Program.IsEnabled)
                    this.Op.Program.Update();
                else if(Config.FanCountdownExtendAlways)
                    this.Op.Program.UpdateCountdown(false, true);
            }
            if(this.FormMain != null && this.FormMain.Visible && this.UpdateMonitorTick++ == 0) {
                this.FormMain.UpdateFan();
                this.FormMain.UpdateSys();
                this.FormMain.UpdateTmp();
            }
            if(this.Icon.IsDynamic && this.UpdateIconTick++ == 0) {
                this.Icon.SetBackground(
                    this.Op.Platform.Fans.GetMode() == BiosData.FanMode.Performance ?
                        GuiIcon.BackgroundType.Warm : GuiIcon.BackgroundType.Cool);
                this.Icon.Update(
                    Conv.GetString(
                        this.Op.Platform.GetMaxTemperature(
                            (this.FormMain == null || !this.FormMain.Visible)
                            && (!this.Op.Program.IsEnabled || this.UpdateProgramTick != 1)),
                        2, 10)
                    + Config.Locale.Get(
                        Config.L_UNIT + "Temperature" + Config.LS_CUSTOM_FONT));
            }
        }
    }
}
