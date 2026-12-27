using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
namespace OmenMon.Library {
    public class ButtonEx : Button {
#region Variables
        protected GraphicsPath Path;
        protected byte HighlightBaseTransparencyValue;
        protected int HighlightRadiusValue;
        protected float HighlightWidthValue;
        protected Color HighlightColorLightValue;
        protected Color HighlightColorDarkValue;
        protected LinearGradientMode HighlightGradientModeValue;
        protected bool CheckedValue;
#endregion
#region Accessors
        public bool Checked {
            get {
                return this.CheckedValue;
            }
            set {
                this.CheckedValue = value;
                Invalidate();
            }
        }
        public byte HighlightBaseTransparency {
            get {
                return this.HighlightBaseTransparencyValue;
            }
            set {
                this.HighlightBaseTransparencyValue = value;
                Invalidate();
            }
        }
        public Color HighlightColorDark {
            get {
                return this.HighlightColorDarkValue;
            }
            set {
                this.HighlightColorDarkValue = value;
                Invalidate();
            }
        }
        public Color HighlightColorLight {
            get {
                return this.HighlightColorLightValue;
            }
            set {
                this.HighlightColorLightValue = value;
                Invalidate();
            }
        }
        public int HighlightRadius {
            get {
                return this.HighlightRadiusValue;
            }
            set {
                this.HighlightRadiusValue = value;
                Invalidate();
            }
        }
        public float HighlightWidth {
            get {
                return this.HighlightWidthValue;
            }
            set {
                this.HighlightWidthValue = value;
                Invalidate();
            }
        }
        public LinearGradientMode HighlightGradientMode {
            get {
                return this.HighlightGradientModeValue;
            }
            set {
                this.HighlightGradientModeValue = value;
                Invalidate();
            }
        }
#endregion
#region Initialization
        public ButtonEx() {
            if(!(this.HighlightBaseTransparency > 0))
                this.HighlightBaseTransparency = 0xC0;
            if(this.HighlightColorDark == Color.Empty)
                this.HighlightColorDark = Color.FromArgb(Config.GuiColorCoolDark);
            if(this.HighlightColorLight == Color.Empty)
                this.HighlightColorLight = Color.FromArgb(Config.GuiColorCoolLite);
            if(!(this.HighlightWidth > 0))
                this.HighlightWidth = 4;
            if(!(this.HighlightRadius > 0))
                this.HighlightRadius = 3;
            this.Path = new GraphicsPath();
        }
#endregion
#region Events
        protected override void OnPaint(PaintEventArgs e) {
            base.OnPaint(e);
            if(this.Checked) {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                for(float f = this.HighlightWidth; f >= 0.01f; f -= 1f) {
                    int alpha = (int) (this.HighlightBaseTransparency
                        - this.HighlightBaseTransparency * f * f
                        / (this.HighlightWidth * this.HighlightWidth));
                    using(LinearGradientBrush Brush = new LinearGradientBrush(
                        this.ClientRectangle,
                        Color.FromArgb(alpha, this.HighlightColorLight),
                        Color.FromArgb(alpha, this.HighlightColorDark),
                        this.HighlightGradientMode)) {
                        using(Pen Pen = new Pen(Brush, f)) {
                            Pen.LineJoin = LineJoin.Round;
                            e.Graphics.DrawPath(Pen, this.Path);
                        }
                    }
                }
            }
        }
        protected override void OnSizeChanged(EventArgs e) {
            base.OnSizeChanged(e);
            this.Path = new GraphicsPath();
            int Diameter = 2 * this.HighlightRadius;
            float Padding = this.HighlightWidth / 2;
            const float RoundDown = 0.5f;
            RectangleF Box = new RectangleF(
                Padding, Padding,
                Diameter, Diameter);
            Path.AddArc(Box, 180, 90);
            Box.X = this.ClientSize.Width - Padding - Diameter - RoundDown;
            Path.AddArc(Box, 270, 90);
            Box.Y = this.ClientSize.Height - Padding - Diameter - RoundDown;
            Path.AddArc(Box, 0, 90);
            Box.X = Padding;
            Path.AddArc(Box, 90, 90);
            Path.CloseFigure();
        }
#endregion
    }
}
