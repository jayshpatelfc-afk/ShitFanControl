using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using OmenMon.External;
using OmenMon.Library;
namespace OmenMon.AppGui {
    public static class Gui {
        private static IntPtr RegistrationHandle;
        private static PowrProf.DeviceNotifyCallbackRoutine RegistrationCallback;
        public static bool IsInitialized { get; private set; }
        public static uint MessageId;
        public enum MessageParam : int {
            Default         =   0,
            AnotherInstance =   1,
            Gui             =   2,
            Key             =   3,
            NoLastParam     = 255,
        }
        public const string DIALOG_FONT = "MS Shell Dlg";
        public const int MB_SYSTEMMODAL = 0x00001000;
        public const int MB_TASKMODAL   = 0x00002000;
        public const int MB_TOPMOST     = 0x00004000;
#region Common Identifiers
        public const string T_BAR = "Bar";
        public const string T_BTN = "Btn";
        public const string T_CHK = "Chk";
        public const string T_CMB = "Cmb";
        public const string T_FRM = "Form";
        public const string T_GRP = "Grp";
        public const string T_LBL = "Lbl";
        public const string T_LNK = "Lnk";
        public const string T_PIC = "Pic";
        public const string T_RDO = "Rdo";
        public const string T_RTF = "Rtf";
        public const string T_TRK = "Trk";
        public const string T_TBL = "Tbl";
        public const string T_TXT = "Txt";
        public const string G_FAN = "Fan";
        public const string G_GPU = "Gpu";
        public const string G_KBD = "Kbd";
        public const string G_TMP = "Tmp";
        public const string G_SET = "Set";
        public const string G_SYS = "Sys";
        public const string M_ACT = "Act";
        public const string M_HDR = "Hdr";
        public const string M_SUB = "Sub";
        public const string X_UNIT = "Unit";
        public const string S_CAP = "Cap";
        public const string S_LVL = "Lvl";
        public const string S_RTE = "Rte";
        public const string S_VAL = "Val";
#endregion
#region Initialization & Termination
        public static void Initialize() {
            if(!IsInitialized) {
               Application.EnableVisualStyles();
               Application.SetCompatibleTextRenderingDefault(false);
               MessageId = RegisterMessage(Config.GuiMessageId);
               GdiFont.Add(OmenMon.Resources.FigureFont);
               IsInitialized = true;
               }
        }
        public static void Close() {
            IsInitialized = false;
        }
#endregion
#region Messaging
        public static bool BroadcastMessage(uint msg, MessageParam param = MessageParam.Default) {
            IntPtr lParam = (IntPtr) param;
            return User32.PostMessage(
                (IntPtr) User32.HWND_BROADCAST,
                msg,
                (IntPtr) Config.AppProcessId,
                lParam);
        }
        public static uint RegisterMessage(string msg) {
            return User32.RegisterWindowMessage(msg);
        }
        public static bool RegisterSuspendResumeNotification(
            Func<IntPtr, uint, IntPtr, uint> Callback) {
            RegistrationHandle = new IntPtr();
            PowrProf.DEVICE_NOTIFY_SUBSCRIBE_PARAMETERS Recipient
                = new PowrProf.DEVICE_NOTIFY_SUBSCRIBE_PARAMETERS();
            RegistrationCallback = new PowrProf.DeviceNotifyCallbackRoutine(Callback);
            Recipient.Callback = RegistrationCallback;
            Recipient.Context = IntPtr.Zero;
            IntPtr RecipientPtr = Marshal.AllocHGlobal(Marshal.SizeOf(Recipient));
            Marshal.StructureToPtr(Recipient, RecipientPtr, false);
            return PowrProf.PowerRegisterSuspendResumeNotification(
                PowrProf.DEVICE_NOTIFY_CALLBACK,
                ref Recipient, ref RegistrationHandle) == 0;
        }
        public static bool UnregisterSuspendResumeNotification() {
            return RegistrationHandle != null ?
                PowrProf.PowerUnregisterSuspendResumeNotification(RegistrationHandle) == 0
                : true;
        }
#endregion
#region Scaling
        public static float GetDeviceCapsDpi(IntPtr handle) {
            IntPtr hDC = User32.GetDC(handle);
            try {
                return 96f * Gdi32.GetDeviceCaps(hDC, Gdi32.DeviceCap.DESKTOPHORZRES)
                    / Gdi32.GetDeviceCaps(hDC, Gdi32.DeviceCap.HORZRES);
            } finally {
                User32.ReleaseDC(handle, hDC);
            }
        }
        public static float GetDeviceContextDpi(IntPtr handle) {
            IntPtr hDC = User32.GetDC(handle);
            try {
                using(Graphics g = Graphics.FromHdc(hDC))
                    return g.DpiX;
            } finally {
                User32.ReleaseDC(handle, hDC);
            }
        }
#endregion
#region Visual
        public static void ShowError(string message, Exception e = null) {
            if(e == null)
                GuiOp.About(
                    Config.Locale.Get(Config.L_GUI_ABOUT + "TitleError"),
                    Config.Locale.Get(Config.L_GUI_ABOUT + "TextErrorPrefix")
                        + message.Replace("\\", "\\\\")
                        + Config.Locale.Get(Config.L_GUI_ABOUT + "TextErrorSuffix"));
            else
                MessageBox.Show(
                    message + Environment.NewLine
                        + Environment.NewLine + e.Source + ": " + e.TargetSite
                        + Environment.NewLine + Environment.NewLine + e.StackTrace,
                    Config.AppName,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button1,
                    (MessageBoxOptions) MB_SYSTEMMODAL);
        }
        public static string ShowPromptInputText(string title, string value = "", IWin32Window owner = null) {
            const int PADDING = 6;
            const int BTN_WIDTH = 25;
            const int BTN_HEIGHT = 21;
            const int BTN_SPACE = 2;
            const int TXT_HEIGHT = 20;
            const int TXT_SPACE = 7;
            const int TXT_TOP_ADJ = 2 * (BTN_HEIGHT - TXT_HEIGHT);
            Size size = new Size(200, 2 * PADDING + TXT_TOP_ADJ + TXT_HEIGHT);
            Form FormInputText = new Form();
            Button BtnAccept = new Button();
            Button BtnCancel = new Button();
            TextBox TxtInput = new TextBox();
            ToolTip Tip = new ToolTip();
            FormInputText.SuspendLayout();
            EventHandler EventTxtInputClick =
                new EventHandler(delegate(object sender, EventArgs e) {
                    ((TextBox) sender).SelectAll(); });
            TxtInput.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            TxtInput.Click += EventTxtInputClick;
            TxtInput.Location = new Point(PADDING, PADDING + TXT_TOP_ADJ);
            TxtInput.MaxLength = 32;
            TxtInput.Name = T_TXT + "Input";
            TxtInput.Size = new Size(size.Width - BTN_SPACE - 2 * BTN_WIDTH - PADDING - TXT_SPACE, TXT_HEIGHT);
            TxtInput.TabIndex = 0;
            TxtInput.Text = value;
            BtnCancel.DialogResult = DialogResult.Cancel;
            BtnCancel.Location = new Point(size.Width - BTN_SPACE - 2 * BTN_WIDTH - PADDING, PADDING);
            BtnCancel.Name = T_BTN + "Cancel";
            BtnCancel.Size = new Size(BTN_WIDTH, BTN_HEIGHT);
            BtnCancel.TabIndex = 1;
            BtnCancel.Text = Config.Locale.Get(Config.L_GUI + T_BTN + "Del");
            BtnCancel.UseVisualStyleBackColor = true;
            BtnAccept.DialogResult = DialogResult.OK;
            BtnAccept.Location = new Point(size.Width - BTN_WIDTH - PADDING, PADDING);
            BtnAccept.Name = T_BTN + "Accept";
            BtnAccept.Size = new Size(BTN_WIDTH, BTN_HEIGHT);
            BtnAccept.TabIndex = 2;
            BtnAccept.Text = Config.Locale.Get(Config.L_GUI + T_BTN + "Set");
            BtnAccept.UseVisualStyleBackColor = true;
            FormInputText.Controls.Add(BtnCancel);
            FormInputText.Controls.Add(BtnAccept);
            FormInputText.Controls.Add(TxtInput);
            FormInputText.AcceptButton = BtnAccept;
            FormInputText.AutoScaleDimensions = new SizeF(6F, 13F);
            FormInputText.AutoScaleMode = AutoScaleMode.Font;
            FormInputText.CancelButton = BtnCancel;
            FormInputText.ClientSize = size;
            FormInputText.FormBorderStyle = FormBorderStyle.FixedToolWindow;
            FormInputText.Icon = OmenMon.Resources.IconTray;
            FormInputText.MaximizeBox = false;
            FormInputText.MinimizeBox = false;
            FormInputText.Name = T_FRM + "InputText";
            FormInputText.SizeGripStyle = SizeGripStyle.Hide;
            FormInputText.StartPosition = FormStartPosition.CenterParent;
            FormInputText.Text = title;
            Tip.SetToolTip(TxtInput, Config.Locale.Get(Config.L_GUI_TIP + T_TXT + "Input"));
            Tip.SetToolTip(BtnAccept, Config.Locale.Get(Config.L_GUI_TIP + T_BTN + "Accept"));
            Tip.SetToolTip(BtnCancel, Config.Locale.Get(Config.L_GUI_TIP + T_BTN + "Cancel"));
            FormInputText.ResumeLayout(false);
            try {
                if(FormInputText.ShowDialog(owner) == DialogResult.OK)
                    return TxtInput.Text;
                else
                    return "";
            } finally {
                TxtInput.Click -= EventTxtInputClick;
                Tip.Dispose();
                FormInputText.Close();
            }
        }
        public static void ShowPromptReboot() {
            if(MessageBox.Show(Config.Locale.Get(Config.L_GUI + "PromptReboot"),
                Config.AppName,
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Asterisk,
                MessageBoxDefaultButton.Button1,
                (MessageBoxOptions) MB_SYSTEMMODAL) == DialogResult.Yes)
            Os.RestartSystem();
        }
        public static void ShowToFront(IntPtr window) {
            User32.ShowWindow(window, User32.SW_MINIMIZE);
            User32.ShowWindow(window, User32.SW_RESTORE);
            User32.ShowWindow(window, User32.SW_SHOWNORMAL);
            User32.SetForegroundWindow(window);
            User32.SwitchToThisWindow(window, false);
        }
#endregion
    }
}
