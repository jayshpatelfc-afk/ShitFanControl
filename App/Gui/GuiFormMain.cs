using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using OmenMon.External;
using OmenMon.Hardware.Bios;
using OmenMon.Hardware.Platform;
using OmenMon.Library;
namespace OmenMon.AppGui {
    public partial class GuiFormMain : Form {
#region Variables
        private ColorDialogEx ColorPicker;
        private List<Object> ColorPresets;
        private List<Object> FanModes;
        private List<Object> FanPrograms;
        private Font FigureFont;
        internal GuiKbd Kbd;
        private int LastDpi;
        private string SysInfo;
        private string SysStatus;
        private GuiTray Context;
        private System.ComponentModel.IContainer Components;
#endregion Variables
#region Construction & Disposal
        public GuiFormMain() {
            this.Context = GuiTray.Context;
            this.Components = new System.ComponentModel.Container();
            ColorPresets = new List<Object>();
            FanModes = new List<Object>();
            FanPrograms = new List<Object>();
            Initialize();
            this.LastDpi = (int) Gui.GetDeviceContextDpi(IntPtr.Zero);
            if(Context.Op.Platform.System.GetKbdBacklightSupport()
                && Context.Op.Platform.System.GetKbdColorSupport()) {
                this.Kbd = new GuiKbd(this.Context);
                this.PicKbd.Image = Kbd.GetImage();
                this.ColorPicker = new ColorDialogEx(UpdateKbdCallback);
                this.ColorPicker.CustomColors = Kbd.UpdateColorPicker(Config.GuiColorPickerCustom);
            } else
                this.PicKbd.Image = OmenMon.Resources.KeyboardOff;
            SetupFanCtl();
            SetupSys();
            SetupTmp();
            UpdateAll();
            UpdateSysMsg(
                Conv.RTF_CF6 + Config.AppName + " "
                + Conv.RTF_CF5 + Config.AppVersion + " "
                + Conv.RTF_CF2 + Config.Locale.Get(Config.L_GUI_MAIN + Gui.G_SYS + "MsgWelcome"));
        }
        protected override void Dispose(bool isDisposing) {
            if(isDisposing && Components != null)
                Components.Dispose();
            base.Dispose(isDisposing);
        }
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData) {
            if(keyData == Keys.F1) {
                GuiOp.About();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }
        protected override bool ProcessDialogKey(Keys keyData) {
            if(Form.ModifierKeys == Keys.None && keyData == Keys.Escape) {
                this.Close();
                return true;
            }
            return base.ProcessDialogKey(keyData);
        }
        protected override void WndProc(ref Message m) {
            if(m.Msg == User32.WM_DPICHANGED)
                    UpdateDpi(m.WParam.ToInt32() & 0xFFFF);
            base.WndProc(ref m);
        }
#endregion
#region Event Actions
        private void EventActionBacklight(object sender, EventArgs e) {
            if(Kbd != null)
                Kbd.SetBacklight(!this.ChkKbdBacklight.Checked);
            else
                Context.Op.Platform.System.SetKbdBacklight(!this.ChkKbdBacklight.Checked);
            UpdateKbd();
        }
        private void EventActionColorPresetDel(object sender, EventArgs e) {
            if(this.CmbKbdColorPreset.SelectedValue == null || (string) this.CmbKbdColorPreset.SelectedValue == "")
                MessageBox.Show(
                    this,
                    Config.Locale.Get(Config.L_GUI_MAIN + "KbdColorPresetDelNoSel"),
                    Config.Locale.Get(Config.L_GUI_MAIN + "KbdColorPresetDel"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Exclamation);
            else if(MessageBox.Show(
                    this,
                    Config.Locale.Get(Config.L_GUI_MAIN + "KbdColorPresetDelPrompt") + ": "
                        + ((object) this.CmbKbdColorPreset.SelectedItem)
                            .GetType()
                            .GetProperty("Text")
                            .GetValue(this.CmbKbdColorPreset.SelectedItem, null)
                        + Environment.NewLine
                        + Config.Locale.Get(Config.L_GUI_MAIN + "KbdColorPresetDelConfirm"),
                    Config.Locale.Get(Config.L_GUI_MAIN + "KbdColorPresetDel"),
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Asterisk,
                    MessageBoxDefaultButton.Button2) == DialogResult.Yes)
                Config.ColorPreset.Remove((string) this.CmbKbdColorPreset.SelectedValue);
            Context.Menu.Create();
            this.CmbKbdColorPreset.DataSource = null;
            UpdateKbd();
            Config.Save();
        }
        private void EventActionColorPresetSet(object sender, EventArgs e) {
            string name;
            if((name = Gui.ShowPromptInputText(
                Config.Locale.Get(Config.L_GUI_MAIN + Gui.G_KBD + "ColorPresetAdd"),
                Config.Locale.Get(Config.L_GUI_MAIN + Gui.G_KBD + "ColorPresetAddValueDefault"),
                this)) != "")
                Config.ColorPreset[name] = new BiosData.ColorTable(Kbd.GetColors(), true);
            Context.Menu.Create();
            this.CmbKbdColorPreset.DataSource = null;
            UpdateKbd();
            Config.Save();
        }
        private void EventActionFanSet(object sender, EventArgs e) {
            bool isFanMax = Context.Op.Platform.Fans.GetMax();
            bool isFanOff = Context.Op.Platform.Fans.GetOff();
            if(this.RdoFanProg.Checked) {
                if(this.CmbFanProg.SelectedValue != null
                    && (string) this.CmbFanProg.SelectedValue != ""
                    && Config.FanProgram.ContainsKey(
                        (string) this.CmbFanProg.SelectedValue)) {
                    if(isFanOff)
                        Context.Op.Platform.Fans.SetOff(false);
                    if(isFanMax)
                        Context.Op.Platform.Fans.SetMax(false);
                    Context.Op.Program.Run((string) this.CmbFanProg.SelectedValue);
                    Context.UpdateProgramTick = 1;
                } else {
                    MessageBox.Show(
                        this,
                        Config.Locale.Get(Config.L_GUI_MAIN + Gui.G_FAN + "ProgSetNoSel"),
                        Config.Locale.Get(Config.L_GUI_MAIN + Gui.G_FAN + "ProgSet"),
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Exclamation);
                }
            } else if(this.RdoFanOff.Checked) {
                Context.Op.Program.Terminate();
                if(!isFanOff) {
                    if(isFanMax)
                        Context.Op.Platform.Fans.SetMax(false);
                    Context.Op.Platform.Fans.SetOff(true);
                }
            } else if(this.RdoFanMax.Checked) {
                Context.Op.Program.Terminate();
                if(!isFanMax) {
                     if(isFanOff)
                         Context.Op.Platform.Fans.SetOff(false);
                     Context.Op.Platform.Fans.SetMax(true);
                }
            } else if(this.RdoFanConst.Checked) {
                Context.Op.Program.Terminate();
                if(this.TrkFan0Lvl.Value == this.TrkFan0Lvl.Minimum
                    && this.TrkFan1Lvl.Value == this.TrkFan1Lvl.Minimum) {
                    if(!isFanOff)
                        Context.Op.Platform.Fans.SetOff(true);
                } else if(this.TrkFan0Lvl.Value == this.TrkFan0Lvl.Maximum
                    && this.TrkFan1Lvl.Value == this.TrkFan1Lvl.Maximum) {
                    if(!isFanMax)
                        Context.Op.Platform.Fans.SetMax(true);
                } else {
                    if(isFanMax)
                        Context.Op.Platform.Fans.SetMax(false);
                    if(isFanOff)
                        Context.Op.Platform.Fans.SetOff(false);
                    Context.Op.Platform.Fans.SetLevels(new byte[] {
                        this.TrkFan0Lvl.Value == this.TrkFan0Lvl.Minimum ? (byte) 0 : (byte) this.TrkFan0Lvl.Value,
                        this.TrkFan1Lvl.Value == this.TrkFan1Lvl.Minimum ? (byte) 0 : (byte) this.TrkFan1Lvl.Value});
                    Context.Op.Platform.Fans.SetMode(
                        Context.Op.Platform.Fans.GetMode());
                }
            } else if(this.RdoFanAuto.Checked) {
                Context.Op.Program.Terminate();
                BiosData.FanMode fanModeNow = Context.Op.Platform.Fans.GetMode();
                BiosData.FanMode fanModeAsk = (BiosData.FanMode) Enum.Parse(
                    typeof(BiosData.FanMode),
                    (string) this.CmbFanMode.SelectedValue);
                if(isFanOff)
                    Context.Op.Platform.Fans.SetOff(false);
                if(isFanMax)
                    Context.Op.Platform.Fans.SetMax(false);
                Context.Op.Platform.Fans.SetLevels(new byte[] {Byte.MaxValue, Byte.MaxValue});
                Context.Op.Platform.Fans.SetMode(fanModeAsk);
            }
            this.BtnFanSet.Checked = false;
        }
        private void EventActionHelp(object sender, EventArgs e) {
            GuiOp.About();
            ((System.ComponentModel.CancelEventArgs) e).Cancel = true;
        }
#endregion
#region Events
        private void EventColorInput(object sender, EventArgs e) {
            try {
                Kbd.SetColors(new BiosData.ColorTable(this.TxtKbdColorVal.Text));
                this.TxtKbdColorVal.ForeColor = Color.Empty;
            } catch {
                this.TxtKbdColorVal.ForeColor = Color.Red;
            }
        }
        private void EventColorPick(object sender, MouseEventArgs e) {
            if(Kbd == null || !Kbd.GetBacklight())
                return;
            this.ColorPicker.Title = Config.Locale.Get(Config.L_GUI_MAIN + "KbdColorPick" + Kbd.SetZone(e.X, e.Y).ToString());
            this.ColorPicker.Color = Color.FromArgb(Kbd.GetColor());
            this.ColorPicker.CustomColors = Kbd.UpdateColorPicker(this.ColorPicker.CustomColors);
            this.ColorPicker.ShowDialog();
        }
        private void EventColorPreset(object sender, EventArgs e) {
            Context.FormMain.Kbd.SetColors(
                Config.ColorPreset[(string) ((ComboBox) sender).SelectedValue]);
            this.TxtKbdColorVal.Text = Kbd.GetParam();
        }
        private void EventFormClosing(object sender, FormClosingEventArgs e) {
            if (e.CloseReason == CloseReason.UserClosing) {
                e.Cancel = true;
                this.Hide();
            }
        }
        private void EventFanModeChanged(object sender, EventArgs e) {
            this.BtnFanSet.Checked = true;
            this.RdoFanAuto.Checked = true;
        }
        private void EventFanProgramChanged(object sender, EventArgs e) {
            this.BtnFanSet.Checked = true;
            this.RdoFanProg.Checked = true;
        }
        private void EventFanRdoChanged(object sender, EventArgs e) {
            if(((Control) sender).Name ==  Gui.T_RDO + Gui.G_FAN + "Const")
                if(((RadioButton) sender).Checked) {
                    this.TrkFan0Lvl.Enabled = true;
                    this.TrkFan1Lvl.Enabled = true;
                } else {
                    this.TrkFan0Lvl.Enabled = false;
                    this.TrkFan1Lvl.Enabled = false;
                }
            this.BtnFanSet.Checked = true;
        }
        private void EventFanTrkChanged(object sender, EventArgs e) {
            if(((Control) sender).Enabled)
                this.BtnFanSet.Checked = true;
        }
        private void EventFormVisibleChanged(object sender, EventArgs e) {
            Context.UpdateMonitorTick = 0;
            if(this.Visible)
                UpdateAll();
        }
#endregion
#region Setup
        public void SetupFanCtl() {
            this.TrkFan0Lvl.Enabled = false;
            this.TrkFan1Lvl.Enabled = false;
            this.CmbFanMode.BeginUpdate();
            this.CmbFanMode.DataSource = null;
            FanModes.Clear();
            List<string> fanModes = Config.FanModesSticky;
            string[] fanModesMore = Enum.GetNames(typeof(BiosData.FanMode));
            Array.Sort(fanModesMore);
            fanModes.AddRange(fanModesMore);
            foreach(string name in new HashSet<string>(fanModes))
                FanModes.Add(new {
                    Text = Config.Locale.Get(Config.L_GUI_MENU + Gui.M_ACT + Gui.G_FAN + "Mode" + name),
                    Value = name });
            this.CmbFanMode.DataSource = FanModes;
            this.CmbFanMode.DisplayMember = "Text";
            this.CmbFanMode.ValueMember = "Value";
            this.CmbFanMode.EndUpdate();
            this.CmbFanProg.BeginUpdate();
            this.CmbFanProg.DataSource = null;
            FanPrograms.Clear();
            foreach(string name in Config.FanProgram.Keys)
                FanPrograms.Add( new { Text = name, Value = name } );
            if(FanPrograms.Count > 0)
               this.CmbFanProg.DataSource = FanPrograms;
            this.CmbFanProg.DisplayMember = "Text";
            this.CmbFanProg.ValueMember = "Value";
            this.CmbFanProg.EndUpdate();
        }
        public void SetupSys() {
            this.SysInfo = "";
            this.SysStatus = "";
            this.UpdateSysRtf();
        }
        public void SetupTmp() {
            for(int i = 0; i < Context.Op.Platform.Temperature.Length; i++)
                SetupTmpItem(i);
        }
        public void SetupTmpItem(int index) {
            string indexString = index.ToString();
            string captionOriginal = Context.Op.Platform.Temperature[index].GetName();
            string captionLocaleId = Config.L_GUI_MAIN + Gui.G_TMP + captionOriginal;
            string captionLocalized = Config.Locale.Get(captionLocaleId);
            Label label = ((Label) this.GrpTmp.Controls.Find(
                Gui.T_LBL + Gui.G_TMP + indexString + Gui.S_CAP, false)[0]);
            Label labelValue =
                ((Label) this.GrpTmp.Controls[this.GrpTmp.Controls.IndexOf(label) + 1]);
            if(!Context.Op.Platform.TemperatureUse[index])
                label.Font = new Font(label.Font, FontStyle.Strikeout);
            label.Text = captionLocalized == captionLocaleId ?
                captionOriginal : captionLocalized;
            string toolTipLocaleId = Config.L_GUI_TIP + Gui.G_TMP + captionOriginal;
            string toolTipLocalized = Config.Locale.Get(toolTipLocaleId);
            string toolTip = toolTipLocalized != toolTipLocaleId ?
                toolTipLocalized : Config.Locale.Get(Config.L_GUI_TIP + Gui.G_TMP + "Unknown");
            this.Tip.SetToolTip(label, toolTip);
            this.Tip.SetToolTip(labelValue, toolTip);
        }
#endregion
#region Updates
        public void UpdateAll() {
            UpdateDpi(this.LastDpi);
            UpdateFan();
            UpdateFanCtl();
            UpdateKbd();
            UpdateSys();
            UpdateTmp();
        }
        private void UpdateDpi(int dpi) {
            if(Config.GuiDpiChangeResize) {
                this.SuspendLayout();
                this.AutoSize = false;
                this.Size = new Size(
                    (int) (1080 + ((dpi - 96) * Config.DpiSizeAdjFactorX / 100)),
                    (int) (441 + ((dpi - 96) * Config.DpiSizeAdjFactorY / 100)));
                this.AutoSize = true;
                this.ResumeLayout(false);
                this.LastDpi = dpi;
            }
        }
        public void UpdateFan() {
            Context.Op.Platform.UpdateFans();
            try {
                this.LblFan0Val.Text = Context.Op.Platform.Fans.Fan[0].GetSpeed().ToString(Config.FormatFanSpeed);
                this.LblFan1Val.Text = Context.Op.Platform.Fans.Fan[1].GetSpeed().ToString(Config.FormatFanSpeed);
            } catch { }
            try {
                if(!this.TrkFan0Lvl.Enabled)
                    this.TrkFan0Lvl.Value = Conv.GetConstrained(
                        Context.Op.Platform.Fans.Fan[0].GetLevel(), this.TrkFan0Lvl.Minimum, this.TrkFan1Lvl.Maximum);
                if(!this.TrkFan1Lvl.Enabled)
                    this.TrkFan1Lvl.Value = Conv.GetConstrained(
                        Context.Op.Platform.Fans.Fan[1].GetLevel(), this.TrkFan1Lvl.Minimum, this.TrkFan1Lvl.Maximum);
            } catch { }
            try {
                this.BarFan0Rte.Value = Context.Op.Platform.Fans.Fan[0].GetRate();
                this.BarFan1Rte.Value = Context.Op.Platform.Fans.Fan[1].GetRate();
                this.LblFan0Rte.Text = this.BarFan0Rte.Value.ToString();
                this.LblFan1Rte.Text = this.BarFan1Rte.Value.ToString();
            } catch { }
            int countdown = Context.Op.Platform.Fans.GetCountdown();
            this.LblFanCountdown.Text = countdown > 0 ?
                countdown.ToString() + Config.Locale.Get(Config.L_UNIT + "TimeSecond" + Config.LS_CUSTOM_FONT) : "";
            if(this.RdoFanConst.Checked == true && countdown < Config.UpdateMonitorInterval + Config.FanCountdownExtendThreshold) {
                Context.Op.Platform.Fans.SetMode(Context.Op.Platform.Fans.GetMode());
                Context.Op.Platform.Fans.SetCountdown(Config.FanCountdownExtendInterval);
            }
            if(!this.BtnFanSet.Checked && !this.CmbFanMode.DroppedDown)
            try {
                this.CmbFanMode.SelectedValue = Enum.GetName(typeof(BiosData.FanMode), Context.Op.Platform.Fans.GetMode());
            } catch { }
            if(!this.BtnFanSet.Checked && !this.CmbFanProg.DroppedDown)
            try {
                this.CmbFanProg.SelectedValue = Context.Op.Program.GetName();
            } catch { }
        }
        public void UpdateFanCtl() {
            bool isFanMax = Context.Op.Platform.Fans.GetMax();
            bool isFanOff = Context.Op.Platform.Fans.GetOff();
            if(Context.Op.Program.IsEnabled)
                this.RdoFanProg.Checked = true;
            else if(isFanOff)
                this.RdoFanOff.Checked = true;
            else if(isFanMax)
                this.RdoFanMax.Checked = true;
            else if(this.TrkFan0Lvl.Enabled)
                this.RdoFanConst.Checked = true;
            else
                this.RdoFanAuto.Checked = true;
            this.BtnFanSet.Checked = false;
        }
        public void UpdateKbd() {
            this.TxtKbdColorVal.ForeColor = Color.Empty;
            if(!Context.Op.Platform.System.GetKbdBacklightSupport()) {
                this.ChkKbdBacklight.Checked = false;
                this.ChkKbdBacklight.Enabled = false;
            } else if(Kbd != null)
                this.ChkKbdBacklight.Checked = Kbd.GetBacklight();
            else
                this.ChkKbdBacklight.Checked =
                    Context.Op.Platform.System.GetKbdBacklight() == BiosData.Backlight.On ? true : false;
            if(Kbd == null || !Kbd.GetBacklight()) {
                this.CmbKbdColorPreset.DataSource = null;
                this.CmbKbdColorPreset.Enabled = false;
                this.TxtKbdColorVal.Enabled = false;
                this.TxtKbdColorVal.Text = "";
                this.BtnKbdColorPresetDel.Enabled = false;
                this.BtnKbdColorPresetSet.Enabled = false;
                this.PicKbd.Cursor = Cursors.Default;
            } else {
                this.CmbKbdColorPreset.BeginUpdate();
                ColorPresets.Clear();
                foreach(string name in Config.ColorPreset.Keys)
                    ColorPresets.Add( new { Text = name.StartsWith(Config.ColorPresetDefaultPrefix) ?
                        Config.Locale.Get(Config.L_GUI_MENU + Gui.M_ACT + Gui.G_KBD + "ColorPreset" + name) : name, Value = name } );
                this.CmbKbdColorPreset.DataSource = ColorPresets;
                this.CmbKbdColorPreset.DisplayMember = "Text";
                this.CmbKbdColorPreset.ValueMember = "Value";
                this.CmbKbdColorPreset.SelectedValue = Kbd.GetPreset();
                this.CmbKbdColorPreset.Enabled = true;
                this.CmbKbdColorPreset.EndUpdate();
                this.TxtKbdColorVal.Enabled = true;
                this.TxtKbdColorVal.Text = Kbd.GetParam();
                this.BtnKbdColorPresetDel.Enabled = true;
                this.BtnKbdColorPresetSet.Enabled = true;
                this.PicKbd.Cursor = Cursors.Hand;
            }
        }
        public void UpdateKbdCallback(int color) {
            Kbd.SetColor(ColorTranslator.FromWin32(color).ToArgb());
            this.TxtKbdColorVal.Text = Kbd.GetParam();
            this.CmbKbdColorPreset.SelectedValue = Kbd.GetPreset();
        }
        public void UpdateSys() {
            Context.Op.Platform.UpdateSystem();
            this.SysInfo = ""
                + Conv.RTF_CF6 + Context.Op.Platform.System.GetManufacturer() + " "
                + Conv.RTF_CF5 + Context.Op.Platform.System.GetProduct() + " "
                + Conv.RTF_CF1 + Context.Op.Platform.System.GetVersion() + " "
                + Config.Locale.Get(Config.L_GUI_MAIN + Gui.G_SYS + "Born") + " "
                    + Context.Op.Platform.System.GetBornDate() + " "
                + (Context.Op.Platform.System.GetDefaultCpuPowerLimit4() == 0 ? ""
                    : Conv.RTF_CF5 + Context.Op.Platform.System.GetDefaultCpuPowerLimit4().ToString()
                    + Conv.RTF_CF1 + Config.Locale.Get(Config.L_UNIT + "Power") + " ")
                + Conv.RTF_CF1 + (Context.Op.Platform.System.IsFullPower() ?
                    Config.Locale.Get(Config.L_GUI_MAIN + Gui.G_SYS + "Adapter"
                        + Enum.GetName(typeof(BiosData.AdapterStatus),
                            Context.Op.Platform.System.GetAdapterStatus()))
                    : Config.Locale.Get(Config.L_GUI_MAIN + Gui.G_SYS + "AdapterBatteryPower"))
                    + Conv.RTF_LINE
                + Conv.RTF_CF1 + Config.Locale.Get(Config.L_GUI_MAIN + Gui.G_SYS + "Gpu") + " "
                    + Conv.RTF_CF5 + Enum.GetName(typeof(BiosData.GpuMode), Context.Op.Platform.System.GetGpuMode(true)) + " "
                + Conv.RTF_CF1 + Config.Locale.Get(Config.L_GUI_MAIN + Gui.G_SYS + "GpuDState") + " "
                    + Conv.RTF_CF5 + Enum.GetName(typeof(BiosData.GpuDState), Context.Op.Platform.System.GetGpuDState(true)) + " "
                + (Context.Op.Platform.System.GetGpuCustomTgp() == BiosData.GpuCustomTgp.On ?
                    Conv.RTF_CF6 + Config.Locale.Get(Config.L_GUI_MAIN + Gui.G_SYS + "GpuCustomTgp")
                    : Conv.RTF_CF1 + Conv.RTF_STRIKE1 + Config.Locale.Get(Config.L_GUI_MAIN + Gui.G_SYS + "GpuCustomTgp") + Conv.RTF_STRIKE0) + " "
                + (Context.Op.Platform.System.GetGpuPpab() == BiosData.GpuPpab.On ?
                    Conv.RTF_CF6 + Config.Locale.Get(Config.L_GUI_MAIN + Gui.G_SYS + "GpuPpab")
                    : Conv.RTF_CF1 + Conv.RTF_STRIKE1 + Config.Locale.Get(Config.L_GUI_MAIN + Gui.G_SYS + "GpuPpab") + Conv.RTF_STRIKE0) + " "
                + Conv.RTF_CF1 + Config.Locale.Get(
                    Config.L_GUI_MAIN + Gui.G_SYS + "Throttling"
                        + Enum.GetName(typeof(BiosData.Throttling),
                    Context.Op.Platform.System.GetThrottling())) + Conv.RTF_LINE
                + Conv.RTF_CF2;
            UpdateSysRtf();
        }
        public void UpdateSysMsg(string message = "") {
            if(message != "")
                message = message + Conv.RTF_CF1 + " @ " + DateTime.Now.ToString(Config.TimestampFormat);
            this.SysStatus = message;
            UpdateSysRtf();
        }
        private void UpdateSysRtf() {
            this.RtfSysInfo.Rtf =
                Config.SysInfoRtfHeader
                + Conv.GetUnicodeStringRtf(this.SysInfo)
                + Conv.GetUnicodeStringRtf(this.SysStatus)
                + Config.SysInfoRtfFooter;
        }
        public void UpdateTmp() {
            Context.Op.Platform.UpdateTemperature();
            for(int i = 0; i < Context.Op.Platform.Temperature.Length; i++)
                UpdateTmpItem(i);
        }
        private void UpdateTmpItem(int index) {
            string prefix = Gui.T_LBL + Gui.G_TMP + index.ToString();
            int value = Context.Op.Platform.Temperature[index].GetValue();
            PlatformData.ValueTrend valueTrend = Context.Op.Platform.Temperature[index].GetValueTrend();
            Label labelCaption = ((Label) this.GrpTmp.Controls.Find(prefix + Gui.S_CAP, false)[0]);
            Label labelValue = ((Label) this.GrpTmp.Controls[this.GrpTmp.Controls.IndexOf(labelCaption) + 1]);
            labelCaption.Enabled = value > 0;
            labelValue.Text = value == 0 ? "" :
                value.ToString() + Config.Locale.Get(Config.L_UNIT + "Temperature" + Config.LS_CUSTOM_FONT)
                + (valueTrend == PlatformData.ValueTrend.Unchanged ?
                    Conv.GetChar(Conv.SpecialChar.SpaceEn) : valueTrend == PlatformData.ValueTrend.Ascending ?
                        Conv.GetChar(Conv.SpecialChar.SupPlus) : Conv.GetChar(Conv.SpecialChar.SupMinus));
        }
#endregion
    }
}
