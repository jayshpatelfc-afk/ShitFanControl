using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using OmenMon.External;
using OmenMon.Library;
namespace OmenMon.AppGui {
    public class GuiIcon {
#region Data
        public enum BackgroundType : byte {
            Empty   = 0x00,
            Outline = 0x01,
            Cool    = 0x02,
            Warm    = 0x03,
            Default = 0xFF
        }
        public BackgroundType Background { get; private set; }
        public bool IsConfigured { get; private set; }
        public bool IsDynamic { get; private set; }
        public bool IsDynamicBackground { get; private set; }
        private GuiTray Context;
        private IntPtr LastHandle;
        private Size Size;
        private Rectangle Box;
        private Bitmap Template;
        private Font TextFont;
        private StringFormat TextFormat;
        private string LastMessage;
#endregion
#region Configuration
        public GuiIcon(GuiTray context) {
            this.Context = context;
            SetSize();
            SetTextFormat();
            SetDynamicBackground(Config.GuiDynamicIconHasBackground);
            SetDynamic(Config.GuiDynamicIcon);
        }
        public void Configure() {
            if(this.Template != null)
                this.Template.Dispose();
            this.LastMessage = null;
            if(this.IsDynamic) {
                this.Template = this.Background == BackgroundType.Outline ?
                    new Bitmap(OmenMon.Resources.IconTrayOutline.ToBitmap(), this.Size)
                    : new Bitmap(this.Size.Width, this.Size.Height);
                using Graphics Canvas = Graphics.FromImage(Template);
                Canvas.SmoothingMode = SmoothingMode.HighQuality;
                Canvas.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;
                if(this.IsDynamicBackground)
                    Canvas.FillPolygon(
                        new LinearGradientBrush(
                            this.Box,
                            Color.FromArgb(this.Background == BackgroundType.Cool ? Config.GuiColorCoolDark : Config.GuiColorWarmDark),
                            Color.FromArgb(this.Background == BackgroundType.Cool ? Config.GuiColorCoolLite : Config.GuiColorWarmLite),
                            this.Background == BackgroundType.Cool ? LinearGradientMode.Vertical : LinearGradientMode.Horizontal),
                        new Point[] {
                            new Point(Size.Width / 2, 0),
                            new Point(Size.Width, Size.Height / 2),
                            new Point(Size.Width / 2, Size.Height),
                            new Point(0, Size.Height / 2),
                            new Point(Size.Width / 2, 0)
                        });
                else if(this.Background != BackgroundType.Outline)
                   this.Template.SetPixel(0, 0, Color.Black);
            }
            this.IsConfigured = true;
            Update("");
        }
        public void Reset() {
            this.Context.Notification.Icon = OmenMon.Resources.IconTray;
        }
        public void SetBackground(BackgroundType newBackground) {
            if(this.Background != newBackground) {
                this.Background = newBackground;
                this.IsConfigured = false;
            }
        }
        public void SetDynamic(bool flag) {
            if(this.IsDynamic != flag) {
                this.IsConfigured = false;
                this.IsDynamic = flag;
                Configure();
            }
        }
        public void SetDynamicBackground(bool flag) {
            if(this.IsDynamicBackground != flag) {
                this.IsDynamicBackground = flag;
                if(!this.IsDynamicBackground)
                    SetBackground(BackgroundType.Empty);
                else
                    SetBackground(BackgroundType.Cool);
                this.IsConfigured = false;
            }
        }
        public void SetSize() {
            this.Size = SystemInformation.SmallIconSize;
            this.Size.Height = this.Size.Width *= Config.GuiDynamicIconUpscaleRatio;
            this.Box = new Rectangle(Point.Empty, Size);
            this.IsConfigured = false;
        }
        public void SetTextFormat() {
            this.TextFont = new Font(
                GdiFont.Get(0),
                (int) Math.Round(Config.GuiDynamicIconFontSizeRatio * Size.Width),
                FontStyle.Regular,
                GraphicsUnit.Pixel);
            this.TextFormat = new StringFormat(StringFormatFlags.FitBlackBox | StringFormatFlags.NoClip | StringFormatFlags.NoWrap);
            this.TextFormat.Alignment = StringAlignment.Center;
            this.TextFormat.LineAlignment = StringAlignment.Center;
            this.TextFormat.Trimming = StringTrimming.None;
            this.IsConfigured = false;
        }
#endregion
#region Update
        public void Update(string message) {
            if(!this.IsConfigured)
                Configure();
            if(!this.IsDynamic)
                Reset();
            else if(this.LastMessage == null || this.LastMessage != message) {
                using Bitmap NewIcon = (Bitmap) this.Template.Clone();
                using Graphics Canvas = Graphics.FromImage(NewIcon);
                using GraphicsPath CanvasPath = new GraphicsPath();
                CanvasPath.AddString(message, TextFont.FontFamily, (int) FontStyle.Regular, (Canvas.DpiY * TextFont.SizeInPoints / 72), Box, TextFormat);
                Canvas.FillPath(Brushes.White, CanvasPath);
                User32.DestroyIcon(this.LastHandle);
                this.LastHandle = NewIcon.GetHicon();
                this.Context.Notification.Icon = System.Drawing.Icon.FromHandle(this.LastHandle);
            }
        }
#endregion
    }
}
