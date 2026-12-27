using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows.Forms;
using OmenMon.Hardware.Bios;
using OmenMon.Hardware.Ec;
using OmenMon.Library;
namespace OmenMon.AppGui {
#region Renderer Override
    public class GuiMenuCustomRenderer : ToolStripProfessionalRenderer {
        private bool IsNoSelect(object item) {
            try {
                if(((string) item).Contains(GuiMenu.MENU_TAG_NO_SELECT))
                    return true;
            } catch { }
            return false;
        }
        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e) {
            if(!IsNoSelect(e.Item.Tag))
               base.OnRenderMenuItemBackground(e);
        }
    }
#endregion
    public class GuiMenu {
#region Constants
        private const string P_FAN_MODE = Gui.M_ACT + Gui.G_FAN + "Mode";
        private const string X_FAN_MODE_LEGACY = "L";
        private const string P_FAN_PROG = Gui.M_ACT + Gui.G_FAN + "Prog";
        private const string P_GPU_POWER = Gui.M_ACT + Gui.G_GPU + "Power";
        private const string S_GPU_POWER_MAX = "Max";
        private const string S_GPU_POWER_MED = "Med";
        private const string S_GPU_POWER_MIN = "Min";
        private const string P_GPU_REFRESH = Gui.M_ACT + Gui.G_GPU + "Refresh";
        private const string S_GPU_REFRESH_HIGH = "High";
        private const string S_GPU_REFRESH_LOW = "Low";
        private const string P_GPU_MODE = Gui.M_ACT + Gui.G_GPU + "Mode";
        private const string S_GPU_MODE_DISCRETE = "Discrete";
        private const string S_GPU_MODE_OPTIMUS = "Optimus";
        private const string P_KBD_COLOR_PRESET = Gui.M_ACT + Gui.G_KBD + "ColorPreset";
        private const string X_KBD_COLOR_PRESET_DEFAULT = Config.ColorPresetDefaultPrefix;
        private const string P_SET_TASK = Gui.M_ACT + Gui.G_SET + "Task";
        private const string S_SET_TASK_GUI = "Gui";
        private const string S_SET_TASK_KEY = "Key";
        private const string S_SET_TASK_MUX = "Mux";
        private const string S_TOGGLE_FORM_MAIN_HIDE = "Hide";
        private const string I_APPNAME = Gui.M_HDR + "App";
        private const string I_APPLANG = Gui.M_HDR + "AppLang";
        private const string I_FAN = Gui.M_SUB + Gui.G_FAN;
        private const string I_FAN_MAX = Gui.M_ACT + Gui.G_FAN + "Max";
        private const string I_FAN_OFF = Gui.M_ACT + Gui.G_FAN + "Off";
        private const string I_GPU = Gui.M_SUB + Gui.G_GPU;
        private const string I_GPU_DISPLAY_COLOR = Gui.M_ACT + Gui.G_GPU + "DisplayColor";
        private const string I_GPU_DISPLAY_OFF = Gui.M_ACT + Gui.G_GPU + "DisplayOff";
        private const string I_GPU_POWER_MAX = P_GPU_POWER + S_GPU_POWER_MAX;
        private const string I_GPU_POWER_MED = P_GPU_POWER + S_GPU_POWER_MED;
        private const string I_GPU_POWER_MIN = P_GPU_POWER + S_GPU_POWER_MIN;
        private const string I_GPU_REFRESH_HIGH = P_GPU_REFRESH + S_GPU_REFRESH_HIGH;
        private const string I_GPU_REFRESH_LOW = P_GPU_REFRESH + S_GPU_REFRESH_LOW;
        private const string I_GPU_MODE_DISCRETE = P_GPU_MODE + S_GPU_MODE_DISCRETE;
        private const string I_GPU_MODE_OPTIMUS = P_GPU_MODE + S_GPU_MODE_OPTIMUS;
        private const string I_KBD = Gui.M_SUB + Gui.G_KBD;
        private const string I_KBD_BACKLIGHT = Gui.M_ACT + Gui.G_KBD + "Backlight";
        private const string I_SET = Gui.M_SUB + Gui.G_SET;
        private const string I_SET_STAY_TOP = Gui.M_ACT + Gui.G_SET + "StayTop";
        private const string I_SET_ICON_DYN = Gui.M_ACT + Gui.G_SET + "IconDyn";
        private const string I_SET_ICON_DYN_BG = Gui.M_ACT + Gui.G_SET + "IconDynBg";
        private const string I_SET_TASK_GUI = P_SET_TASK + S_SET_TASK_GUI;
        private const string I_SET_AUTOCONFIG = Gui.M_ACT + Gui.G_SET + "Autoconfig";
        private const string I_SET_TASK_KEY = P_SET_TASK + S_SET_TASK_KEY;
        private const string I_SET_TASK_MUX = P_SET_TASK + S_SET_TASK_MUX;
        private const string I_TOGGLE_FORM_MAIN = Gui.M_ACT + "ToggleFormMain";
        private const string I_EXIT = Gui.M_ACT + "Exit";
        internal const string MENU_TAG_PERSIST = "Persist";
        internal const string MENU_TAG_NO_SELECT = "NoSelect";
#endregion
#region Data & Initialization
        private GuiTray Context;
        private bool IsPersistent;
        private ToolStripMenuItem MenuFan, MenuGpu, MenuKbd, MenuSettings;
        public GuiMenu(GuiTray context) {
            this.Context = context;
            Create();
        }
#endregion
#region Menu Action Events
        private void EventActionAbout(object sender, EventArgs e) {
            GuiOp.About();
        }
        private void EventActionBacklight(object sender, EventArgs e) {
            if(Context.FormMain != null && Context.FormMain.Kbd != null) {
                Context.FormMain.Kbd.SetBacklight(!((ToolStripMenuItem) sender).Checked);
                Context.FormMain.UpdateKbd();
            } else
                Context.Op.Platform.System.SetKbdBacklight(!((ToolStripMenuItem) sender).Checked);
            UpdateKbdBacklight();
        }
        private void EventActionBacklightColor(object sender, EventArgs e) {
            if(Context.FormMain != null && Context.FormMain.Kbd != null) {
                Context.FormMain.Kbd.SetColors(
                    Config.ColorPreset[((ToolStripMenuItem) sender).Name.Remove(0, P_KBD_COLOR_PRESET.Length)]);
                Context.FormMain.UpdateKbd();
            } else
                Context.Op.Platform.System.SetKbdColor(
                    Config.ColorPreset[((ToolStripMenuItem) sender).Name.Remove(0, P_KBD_COLOR_PRESET.Length)]);
            UpdateKbdColorPreset();
        }
        internal void EventActionDisplayOff(object sender, EventArgs e) {
            Os.SetDisplayOff();
            ((ToolStripDropDownItem) ((ToolStripMenuItem) sender).OwnerItem).DropDown.AutoClose = true;
            Context.Notification.ContextMenuStrip.Hide();
        }
        internal void EventActionExit(object sender, EventArgs e) {
            Application.Exit();
        }
        private void EventActionFanMax(object sender, EventArgs e) {
            Context.Op.Platform.Fans.SetMax(!((ToolStripMenuItem) sender).Checked);
            if(Context.FormMain != null)
                Context.FormMain.UpdateFanCtl();
            UpdateFan();
        }
        private void EventActionFanOff(object sender, EventArgs e) {
            Context.Op.Platform.Fans.SetOff(!((ToolStripMenuItem) sender).Checked);
            if(Context.FormMain != null)
                Context.FormMain.UpdateFanCtl();
            UpdateFan();
        }
        private void EventActionFanMode(object sender, EventArgs e) {
            BiosData.FanMode fanModeNow = Context.Op.Platform.Fans.GetMode();
            BiosData.FanMode fanModeAsk = (BiosData.FanMode) Enum.Parse(
                typeof(BiosData.FanMode),
                ((ToolStripMenuItem) sender).Name.Remove(0, P_FAN_MODE.Length));
            if(fanModeAsk != fanModeNow) {
                Context.Op.Platform.Fans.SetMode(fanModeAsk);
                if(Context.FormMain != null)
                    Context.FormMain.UpdateFanCtl();
                UpdateFan();
            }
        }
        private void EventActionFanProg(object sender, EventArgs e) {
            string fanProgNameNow = Context.Op.Program.GetName();
            string fanProgNameAsk =
                ((ToolStripMenuItem) sender).Name.Remove(0, P_FAN_PROG.Length);
            if(fanProgNameAsk == fanProgNameNow
                && Context.Op.Program.IsEnabled)
                Context.Op.Program.Terminate();
            else
                Context.Op.Program.Run(fanProgNameAsk);
            Context.UpdateProgramTick = 1;
            if(Context.FormMain != null)
                Context.FormMain.UpdateFanCtl();
            UpdateFan();
        }
        private void EventActionDisplayColor(object sender, EventArgs e) {
            Os.ReloadColorSettings();
        }
        private void EventActionGpuMode(object sender, EventArgs e) {
            BiosData.GpuMode gpuModeNow = Context.Op.Platform.System.GetGpuMode(true);
            BiosData.GpuMode gpuModeAsk =
                ((ToolStripMenuItem) sender).Name.EndsWith(S_GPU_MODE_DISCRETE) ?
                    BiosData.GpuMode.Discrete :
                       Context.Op.Platform.System.GetSystemData()
                       .GpuModeSwitch.HasFlag(BiosData.SysGpuModeSwitch.Supported8) ?
                           BiosData.GpuMode.Optimus : BiosData.GpuMode.Hybrid;
            if(gpuModeAsk != gpuModeNow) {
                Context.Op.Platform.System.SetGpuMode(gpuModeAsk);
                UpdateGpuMode();
                Gui.ShowPromptReboot();
            }
        }
        private void EventActionGpuPower(object sender, EventArgs e) {
            BiosData.GpuPowerData gpuPowerData;
            if(((ToolStripMenuItem) sender).Name.EndsWith(S_GPU_POWER_MAX))
                gpuPowerData = new BiosData.GpuPowerData(BiosData.GpuPowerLevel.Maximum);
            else if(((ToolStripMenuItem) sender).Name.EndsWith(S_GPU_POWER_MED))
                gpuPowerData = new BiosData.GpuPowerData(BiosData.GpuPowerLevel.Medium);
            else
                gpuPowerData = new BiosData.GpuPowerData(BiosData.GpuPowerLevel.Minimum);
            Context.Op.Platform.System.SetGpuPower(gpuPowerData);
            UpdateGpuPower();
        }
        private void EventActionGpuRefresh(object sender, EventArgs e) {
            Os.SetRefreshRate(
                ((ToolStripMenuItem) sender).Name.Remove(0, P_GPU_REFRESH.Length)
                == S_GPU_REFRESH_HIGH ?
                    Config.PresetRefreshRateHigh : Config.PresetRefreshRateLow);
            UpdateGpuRefresh();
        }
        internal void EventActionShowFormMain(object sender, EventArgs e) {
            Context.ToggleFormMain();
       }
        private void EventActionToggleStayOnTop(object sender, EventArgs e) {
            Config.GuiStayOnTop = !Config.GuiStayOnTop;
            if(Context.FormMain != null && Context.FormMain.Visible)
                Context.FormMain.TopMost = Config.GuiStayOnTop;
            Config.Save();
            ((ToolStripMenuItem) sender).Checked = Config.GuiStayOnTop;
        }
        private void EventActionToggleIconDynamic(object sender, EventArgs e) {
            Config.GuiDynamicIcon = !Config.GuiDynamicIcon;
            Context.Icon.SetDynamic(Config.GuiDynamicIcon);
            Context.UpdateIconTick = 0;
            Config.Save();
            ((ToolStripMenuItem) sender).Checked = Context.Icon.IsDynamic;
            ((ToolStripDropDownItem) ((ToolStripItem) sender).OwnerItem)
                .DropDownItems[I_SET_ICON_DYN_BG].Enabled = Context.Icon.IsDynamic;
        }
        private void EventActionToggleIconDynamicBackground(object sender, EventArgs e) {
            Config.GuiDynamicIconHasBackground = !Config.GuiDynamicIconHasBackground;
            Context.Icon.SetDynamicBackground(Config.GuiDynamicIconHasBackground);
            Context.UpdateIconTick = 0;
            Config.Save();
            ((ToolStripMenuItem) sender).Checked = Context.Icon.IsDynamicBackground;
        }
        private void EventActionToggleAutoConfig(object sender, EventArgs e) {
            Config.AutoConfig = !((ToolStripMenuItem) sender).Checked;
            Config.Save();
            ((ToolStripMenuItem) sender).Checked = Config.AutoConfig;
        }
        private void EventActionToggleTask(object sender, EventArgs e) {
            Config.TaskId taskId = (Config.TaskId) Enum.Parse(
                typeof(Config.TaskId),
                ((ToolStripMenuItem) sender).Name.Remove(0, P_SET_TASK.Length));
            Hw.TaskSet(taskId, !((ToolStripMenuItem) sender).Checked);
            ((ToolStripMenuItem) sender).Checked = Hw.TaskGet(taskId);
        }
#endregion
#region Menu Handling Events
        private void EventAppHeaderMouseEnter(object sender, EventArgs e) {
            Context.Notification.ContextMenuStrip.Cursor = Cursors.Hand;
        }
        private void EventAppHeaderMouseLeave(object sender, EventArgs e) {
            Context.Notification.ContextMenuStrip.Cursor = Cursors.Default;
        }
        private void EventDropDownMouseEnter(object sender, EventArgs e) {
            ((ToolStripDropDown) sender).AutoClose = false;
        }
        private void EventDropDownMouseLeave(object sender, EventArgs e) {
            ((ToolStripDropDown) sender).AutoClose = true;
        }
        private void EventDropDownOpening(object sender, CancelEventArgs e) {
            switch(((ToolStripDropDown) sender).OwnerItem.Name) {
                case I_FAN:
                    UpdateFan();
                    break;
                case I_GPU:
                    UpdateGpuMode();
                    UpdateGpuPower();
                    UpdateGpuRefresh();
                    break;
                case I_KBD:
                    UpdateKbdBacklight();
                    UpdateKbdColorPreset();
                    break;
                case I_SET:
                    UpdateSettings();
                    break;
            }
        }
        internal void EventClosing(object sender, ToolStripDropDownClosingEventArgs e) {
            if(e.CloseReason == ToolStripDropDownCloseReason.ItemClicked) {
                if(IsPersistent) {
                    e.Cancel = true;
                    IsPersistent = false;
                }
            }
        }
        internal void EventItemClicked(object sender, ToolStripItemClickedEventArgs e) {
            try {
                if(((string) e.ClickedItem.Tag).Contains(MENU_TAG_PERSIST))
                    IsPersistent = true;
            } catch { }
        }
        internal void EventOpening(object sender, CancelEventArgs e) {
            e.Cancel = false;
            UpdateMain();
        }
#endregion
#region Menu Setup
        public void Create() {
            Delete();
            Context.Notification.ContextMenuStrip.Renderer = new GuiMenuCustomRenderer();
            MenuFan = new ToolStripMenuItem(Config.Locale.Get(Config.L_GUI_MENU + I_FAN), null, null, I_FAN);
            MenuFan.DropDown.MouseEnter += EventDropDownMouseEnter;
            MenuFan.DropDown.MouseLeave += EventDropDownMouseLeave;
            MenuFan.DropDown.Opening += EventDropDownOpening;
            MenuFan.DropDownItems.AddRange(new ToolStripItem[] {
                new ToolStripMenuItem(Config.Locale.Get(Config.L_GUI_MENU + I_FAN_MAX), null, EventActionFanMax, I_FAN_MAX),
                new ToolStripSeparator(),
            });
            if(Config.FanProgram.Keys.Count > 0) {
                foreach(string name in Config.FanProgram.Keys) {
                    MenuFan.DropDownItems.Add(new ToolStripMenuItem(
                        name,
                        null, EventActionFanProg, P_FAN_PROG + name));
                }
                MenuFan.DropDownItems.Add(new ToolStripSeparator());
            }
            foreach(string name in Enum.GetNames(typeof(BiosData.FanMode))) {
                MenuFan.DropDownItems.Add(new ToolStripMenuItem(
                    Config.Locale.Get(Config.L_GUI_MENU + P_FAN_MODE + name),
                    null, EventActionFanMode, P_FAN_MODE + name));
            }
            MenuFan.DropDownItems.AddRange(new ToolStripItem[] {
                new ToolStripSeparator(),
                new ToolStripMenuItem(Config.Locale.Get(Config.L_GUI_MENU + I_FAN_OFF), null, EventActionFanOff, I_FAN_OFF),
            });
            MenuGpu = new ToolStripMenuItem(Config.Locale.Get(Config.L_GUI_MENU + I_GPU), null, null, I_GPU);
            MenuGpu.DropDown.MouseEnter += EventDropDownMouseEnter;
            MenuGpu.DropDown.MouseLeave += EventDropDownMouseLeave;
            MenuGpu.DropDown.Opening += EventDropDownOpening;
            MenuGpu.DropDownItems.AddRange(new ToolStripItem[] {
                new ToolStripMenuItem(Config.PresetRefreshRateHigh.ToString() + " " + Config.Locale.Get(Config.L_UNIT + "Frequency") + " "
                    + Config.Locale.Get(Config.L_GUI_MENU + I_GPU_REFRESH_HIGH), null, EventActionGpuRefresh, I_GPU_REFRESH_HIGH),
                new ToolStripMenuItem(Config.PresetRefreshRateLow.ToString() + " " + Config.Locale.Get(Config.L_UNIT + "Frequency") + " "
                    + Config.Locale.Get(Config.L_GUI_MENU + I_GPU_REFRESH_LOW), null, EventActionGpuRefresh, I_GPU_REFRESH_LOW),
                new ToolStripSeparator(),
                new ToolStripMenuItem(Config.Locale.Get(Config.L_GUI_MENU + I_GPU_POWER_MIN), null, EventActionGpuPower, I_GPU_POWER_MIN),
                new ToolStripMenuItem(Config.Locale.Get(Config.L_GUI_MENU + I_GPU_POWER_MED), null, EventActionGpuPower, I_GPU_POWER_MED),
                new ToolStripMenuItem(Config.Locale.Get(Config.L_GUI_MENU + I_GPU_POWER_MAX), null, EventActionGpuPower, I_GPU_POWER_MAX),
                new ToolStripSeparator(),
                new ToolStripMenuItem(Config.Locale.Get(Config.L_GUI_MENU + I_GPU_DISPLAY_COLOR), null, EventActionDisplayColor, I_GPU_DISPLAY_COLOR),
                new ToolStripMenuItem(Config.Locale.Get(Config.L_GUI_MENU + I_GPU_DISPLAY_OFF), null, EventActionDisplayOff, I_GPU_DISPLAY_OFF),
                new ToolStripSeparator(),
                new ToolStripMenuItem(Config.Locale.Get(Config.L_GUI_MENU + I_GPU_MODE_DISCRETE), null, EventActionGpuMode, I_GPU_MODE_DISCRETE),
                new ToolStripMenuItem(Config.Locale.Get(Config.L_GUI_MENU + I_GPU_MODE_OPTIMUS), null, EventActionGpuMode, I_GPU_MODE_OPTIMUS),
            });
            MenuKbd = new ToolStripMenuItem(Config.Locale.Get(Config.L_GUI_MENU + I_KBD), null, null, I_KBD);
            MenuKbd.DropDown.MouseEnter += EventDropDownMouseEnter;
            MenuKbd.DropDown.MouseLeave += EventDropDownMouseLeave;
            MenuKbd.DropDown.Opening += EventDropDownOpening;
            MenuKbd.DropDownItems.AddRange(new ToolStripItem[] {
                new ToolStripMenuItem(Config.Locale.Get(Config.L_GUI_MENU + I_KBD_BACKLIGHT), null, EventActionBacklight, I_KBD_BACKLIGHT),
                new ToolStripSeparator(),
            });
            foreach(string name in Config.ColorPreset.Keys)
                MenuKbd.DropDownItems.Add(new ToolStripMenuItem(
                    name.StartsWith(X_KBD_COLOR_PRESET_DEFAULT) ? Config.Locale.Get(Config.L_GUI_MENU + P_KBD_COLOR_PRESET + name) : name,
                    null, EventActionBacklightColor, P_KBD_COLOR_PRESET + name));
            MenuSettings = new ToolStripMenuItem(Config.Locale.Get(Config.L_GUI_MENU + I_SET), null, null, I_SET);
            MenuSettings.DropDown.MouseEnter += EventDropDownMouseEnter;
            MenuSettings.DropDown.MouseLeave += EventDropDownMouseLeave;
            MenuSettings.DropDown.Opening += EventDropDownOpening;
            MenuSettings.DropDownItems.AddRange(new ToolStripItem[] {
                new ToolStripMenuItem(Config.Locale.Get(Config.L_GUI_MENU + I_SET_STAY_TOP), null, EventActionToggleStayOnTop, I_SET_STAY_TOP),
                new ToolStripSeparator(),
                new ToolStripMenuItem(Config.Locale.Get(Config.L_GUI_MENU + I_SET_ICON_DYN), null, EventActionToggleIconDynamic, I_SET_ICON_DYN),
                new ToolStripMenuItem(Config.Locale.Get(Config.L_GUI_MENU + I_SET_ICON_DYN_BG), null, EventActionToggleIconDynamicBackground, I_SET_ICON_DYN_BG),
                new ToolStripSeparator(),
                new ToolStripMenuItem(Config.Locale.Get(Config.L_GUI_MENU + I_SET_TASK_GUI), null, EventActionToggleTask, I_SET_TASK_GUI),
                new ToolStripMenuItem(Config.Locale.Get(Config.L_GUI_MENU + I_SET_AUTOCONFIG), null, EventActionToggleAutoConfig, I_SET_AUTOCONFIG),
                new ToolStripSeparator(),
                new ToolStripMenuItem(Config.Locale.Get(Config.L_GUI_MENU + I_SET_TASK_KEY), null, EventActionToggleTask, I_SET_TASK_KEY),
                new ToolStripMenuItem(Config.Locale.Get(Config.L_GUI_MENU + I_SET_TASK_MUX), null, EventActionToggleTask, I_SET_TASK_MUX)
            });
            Context.Notification.ContextMenuStrip.Items.AddRange(new ToolStripItem[] {
                new ToolStripMenuItem(Config.AppName, OmenMon.Resources.Icon.ToBitmap(), EventActionAbout, I_APPNAME),
                new ToolStripMenuItem(Config.Locale.Get(Config.L_GUI + "Translated"), null, null, I_APPLANG),
                new ToolStripSeparator(),
                MenuFan,
                MenuGpu,
                MenuKbd,
                MenuSettings,
                new ToolStripSeparator(),
                new ToolStripMenuItem(Config.Locale.Get(Config.L_GUI_MENU + I_TOGGLE_FORM_MAIN), null, EventActionShowFormMain, I_TOGGLE_FORM_MAIN),
                new ToolStripMenuItem(Config.Locale.Get(Config.L_GUI_MENU + I_EXIT), null, EventActionExit, I_EXIT)
            });
            ((ToolStripMenuItem) Context.Notification.ContextMenuStrip.Items[I_APPNAME]).ShortcutKeyDisplayString = Config.AppVersion;
            Context.Notification.ContextMenuStrip.Items[I_APPNAME].MouseEnter += EventAppHeaderMouseEnter;
            Context.Notification.ContextMenuStrip.Items[I_APPNAME].MouseLeave += EventAppHeaderMouseLeave;
            Context.Notification.ContextMenuStrip.Items[I_APPNAME].Tag = MENU_TAG_NO_SELECT;
            Context.Notification.ContextMenuStrip.Items[I_APPLANG].Tag = MENU_TAG_NO_SELECT + MENU_TAG_PERSIST;
            Context.Notification.ContextMenuStrip.Items[I_APPLANG].Enabled = false;
            Context.Notification.ContextMenuStrip.Items[I_APPLANG].Visible = Config.Locale.Get(Config.L_GUI + "Translated") == "" ? false : true;
        }
        public void Delete() {
            MenuFan = null;
            MenuGpu = null;
            MenuKbd = null;
            MenuSettings = null;
            Context.Notification.ContextMenuStrip.Items.Clear();
        }
#endregion
#region Menu Update
        public void UpdateFan() {
            BiosData.FanMode fanModeNow = Context.Op.Platform.Fans.GetMode();
            string fanModeNameNow = Enum.GetName(typeof(BiosData.FanMode), fanModeNow);
            string fanProgNameNow = Context.Op.Program.GetName();
            bool isFanMax = Context.Op.Platform.Fans.GetMax();
            bool isFanProg = Context.Op.Program.IsEnabled;
            bool isFanOff = Context.Op.Platform.Fans.GetOff();
            ((ToolStripMenuItem) MenuFan.DropDownItems[I_FAN_MAX]).Checked = isFanMax;
            ((ToolStripMenuItem) MenuFan.DropDownItems[I_FAN_OFF]).Checked = isFanOff;
            ((ToolStripMenuItem) MenuFan.DropDownItems[I_FAN_MAX]).Enabled = !isFanOff && !isFanProg;
            ((ToolStripMenuItem) MenuFan.DropDownItems[I_FAN_OFF]).Enabled = !isFanMax && !isFanProg;
            foreach(ToolStripItem item in MenuFan.DropDownItems)
            if(item is ToolStripMenuItem && item.Name.StartsWith(P_FAN_MODE)) {
                ((ToolStripMenuItem) item).Enabled = !isFanMax && !isFanOff && !isFanProg;
                string fanModeName = item.Name.Remove(0, P_FAN_MODE.Length);
                if(fanModeName == fanModeNameNow) {
                    ((ToolStripMenuItem) item).Checked = true;
                    ((ToolStripMenuItem) item).Visible = true;
                } else {
                    ((ToolStripMenuItem) item).Checked = false;
                    if(fanModeName.StartsWith(X_FAN_MODE_LEGACY))
                        ((ToolStripMenuItem) item).Visible = false;
                }
            }
            foreach(ToolStripItem item in MenuFan.DropDownItems)
            if(item is ToolStripMenuItem && item.Name.StartsWith(P_FAN_PROG)) {
                ((ToolStripMenuItem) item).Enabled = !isFanMax && !isFanOff;
                string fanProgName = item.Name.Remove(0, P_FAN_PROG.Length);
                if(isFanProg && fanProgName == fanProgNameNow)
                    ((ToolStripMenuItem) item).Checked = true;
                else
                    ((ToolStripMenuItem) item).Checked = false;
            }
        }
        public void UpdateGpuMode() {
            if(Context.Op.Platform.System.GetGpuModeSupport()) {
                BiosData.GpuMode gpuMode = Context.Op.Platform.System.GetGpuMode(true);
                ((ToolStripMenuItem) MenuGpu.DropDownItems[I_GPU_MODE_DISCRETE]).Checked =
                    gpuMode == BiosData.GpuMode.Discrete;
                ((ToolStripMenuItem) MenuGpu.DropDownItems[I_GPU_MODE_OPTIMUS]).Checked =
                    (gpuMode == BiosData.GpuMode.Hybrid || gpuMode == BiosData.GpuMode.Optimus);
            } else {
                ((ToolStripMenuItem) MenuGpu.DropDownItems[I_GPU_MODE_DISCRETE]).Enabled = false;
                ((ToolStripMenuItem) MenuGpu.DropDownItems[I_GPU_MODE_OPTIMUS]).Enabled = false;
            }
        }
        public void UpdateGpuPower() {
            BiosData.GpuPowerData gpuPowerData = Context.Op.Platform.System.GetGpuPower(true);
            if(gpuPowerData.CustomTgp == BiosData.GpuCustomTgp.On) {
                ((ToolStripMenuItem) MenuGpu.DropDownItems[I_GPU_POWER_MAX]).Checked =
                    gpuPowerData.Ppab == BiosData.GpuPpab.On;
                ((ToolStripMenuItem) MenuGpu.DropDownItems[I_GPU_POWER_MED]).Checked =
                    gpuPowerData.Ppab == BiosData.GpuPpab.Off;
                ((ToolStripMenuItem) MenuGpu.DropDownItems[I_GPU_POWER_MIN]).Checked = false;
            } else {
                ((ToolStripMenuItem) MenuGpu.DropDownItems[I_GPU_POWER_MAX]).Checked = false;
                ((ToolStripMenuItem) MenuGpu.DropDownItems[I_GPU_POWER_MED]).Checked = false;
                ((ToolStripMenuItem) MenuGpu.DropDownItems[I_GPU_POWER_MIN]).Checked = true;
            }
        }
        public void UpdateGpuRefresh() {
            int refreshRate = Os.GetRefreshRate();
            ((ToolStripMenuItem) MenuGpu.DropDownItems[I_GPU_REFRESH_HIGH]).Checked =
                (refreshRate == Config.PresetRefreshRateHigh);
            ((ToolStripMenuItem) MenuGpu.DropDownItems[I_GPU_REFRESH_LOW]).Checked =
                (refreshRate == Config.PresetRefreshRateLow);
        }
        public void UpdateKbdBacklight() {
            if(Context.Op.Platform.System.GetKbdBacklightSupport())
                ((ToolStripMenuItem) MenuKbd.DropDownItems[I_KBD_BACKLIGHT]).Checked =
                    Context.Op.Platform.System.GetKbdBacklight() == BiosData.Backlight.On ? true : false;
            else
                ((ToolStripMenuItem) MenuKbd.DropDownItems[I_KBD_BACKLIGHT]).Enabled = false;
        }
        public void UpdateKbdColorPreset() {
            if(!Context.Op.Platform.System.GetKbdBacklightSupport()
                || !Context.Op.Platform.System.GetKbdColorSupport()) {
                foreach(ToolStripItem item in MenuKbd.DropDownItems)
                    if(item is ToolStripMenuItem && item.Name.StartsWith(P_KBD_COLOR_PRESET))
                        ((ToolStripMenuItem) item).Enabled = false;
                return;
            }
            BiosData.ColorTable colorNow = Context.Op.Platform.System.GetKbdColor();
            foreach(ToolStripItem item in MenuKbd.DropDownItems)
            if(item is ToolStripMenuItem && item.Name.StartsWith(P_KBD_COLOR_PRESET)) {
                string presetName = item.Name.Remove(0, P_KBD_COLOR_PRESET.Length);
                if(colorNow.Zone[0].Value == Config.ColorPreset[presetName].Zone[0].Value
                    && colorNow.Zone[1].Value == Config.ColorPreset[presetName].Zone[1].Value
                    && colorNow.Zone[2].Value == Config.ColorPreset[presetName].Zone[2].Value
                    && colorNow.Zone[3].Value == Config.ColorPreset[presetName].Zone[3].Value)
                    ((ToolStripMenuItem) item).Checked = true;
                else
                    ((ToolStripMenuItem) item).Checked = false;
            }
        }
        public void UpdateMain() {
            ((ToolStripMenuItem) Context.Notification.ContextMenuStrip.Items[I_TOGGLE_FORM_MAIN]).Text =
                Config.Locale.Get(Config.L_GUI_MENU + I_TOGGLE_FORM_MAIN
                + (Context.FormMain == null || !Context.FormMain.Visible ? "" : S_TOGGLE_FORM_MAIN_HIDE));
        }
        public void UpdateSettings() {
            ((ToolStripMenuItem) MenuSettings.DropDownItems[I_SET_STAY_TOP]).Checked = Config.GuiStayOnTop;
            ((ToolStripMenuItem) MenuSettings.DropDownItems[I_SET_ICON_DYN]).Checked = Context.Icon.IsDynamic;
            ((ToolStripMenuItem) MenuSettings.DropDownItems[I_SET_ICON_DYN_BG]).Checked = Context.Icon.IsDynamicBackground;
            ((ToolStripMenuItem) MenuSettings.DropDownItems[I_SET_ICON_DYN_BG]).Enabled = Context.Icon.IsDynamic;
            ((ToolStripMenuItem) MenuSettings.DropDownItems[I_SET_AUTOCONFIG]).Checked = Config.AutoConfig;
            ((ToolStripMenuItem) MenuSettings.DropDownItems[I_SET_TASK_GUI]).Checked = Hw.TaskGet(Config.TaskId.Gui);
            ((ToolStripMenuItem) MenuSettings.DropDownItems[I_SET_TASK_KEY]).Checked = Hw.TaskGet(Config.TaskId.Key);
            ((ToolStripMenuItem) MenuSettings.DropDownItems[I_SET_TASK_MUX]).Checked = Hw.TaskGet(Config.TaskId.Mux);
        }
#endregion
    }
}
