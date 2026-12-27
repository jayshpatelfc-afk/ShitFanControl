using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using OmenMon.Library;
namespace OmenMon.Library {
    public class ProgressBarEx : ProgressBar {
#region Initialization
        public int Inset;
        public LinearGradientMode LinearGradientMode;
        public ProgressBarEx() {
           if(this.Inset <= 0)
               this.Inset = Config.GuiProgressBarInset;
           this.SetStyle(
               ControlStyles.AllPaintingInWmPaint
               | ControlStyles.OptimizedDoubleBuffer
               | ControlStyles.UserPaint, true);
        }
#endregion
#region Rendering
        protected override void OnPaint(PaintEventArgs e) {
            using Image SurfaceImage = new Bitmap(this.Width, this.Height);
            using Graphics Surface = Graphics.FromImage(SurfaceImage);
            Rectangle Box = ClientRectangle;
            Box.Width--;
            if(ProgressBarRenderer.IsSupported)
                ProgressBarRenderer.DrawHorizontalBar(Surface, Box);
            Box.Inflate(- this.Inset, - this.Inset);
            if((Box.Width = Box.Width
                * (this.Value - this.Minimum)
                / (this.Maximum - this.Minimum)) > 0) {
                using LinearGradientBrush Brush = new LinearGradientBrush(
                    Box, this.BackColor, this.ForeColor, this.LinearGradientMode);
                Surface.FillRectangle(Brush, this.Inset, this.Inset, Box.Width, Box.Height);
            }
            e.Graphics.DrawImage(SurfaceImage, Point.Empty);
        }
#endregion
    }
}
