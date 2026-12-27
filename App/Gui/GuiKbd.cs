using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using OmenMon.Hardware.Bios;
using OmenMon.Library;
namespace OmenMon.AppGui {
    public class GuiKbd {
#region Data
        private GuiTray Context;
        private ImageAttributes Attributes;
        private readonly ColorMap[] Map;
        private Bitmap Template;
        private int[] ColorArray;
        private bool IsBacklight;
        private BiosData.KbdZone Zone;
        private Bitmap Image;
#endregion
#region Initialization
        public GuiKbd(GuiTray context) {
            this.Context = context;
            this.Template = new Bitmap(OmenMon.Resources.Keyboard);
            this.Map = new ColorMap[4];
            for(int i = 0; i < 4; i++) {
                this.Map[i] = new ColorMap();
                this.Map[i].OldColor = Color.FromArgb(Config.GuiColorKbdZoneOrig[i]);
            }
            this.Attributes = new ImageAttributes();
            this.ColorArray = new int[4];
            GetHw();
        }
#endregion
#region Backlight
        public bool GetBacklight() {
            return this.IsBacklight;
        }
        public void SetBacklight(bool flag, bool deferUpdate = false) {
            if(this.IsBacklight != flag) {
                this.IsBacklight = flag;
                if(!deferUpdate)
                    Update();
            }
        }
#endregion
#region Color
        public int GetColor() {
            return GetColor(this.Zone);
        }
        public int GetColor(BiosData.KbdZone zone) {
            return this.ColorArray[(int) zone];
        }
        public int GetColorReverse(BiosData.KbdZone zone) {
            return Conv.GetColorReverse(this.ColorArray[(int) zone]);
        }
        public int[] GetColors() {
            return ColorArray;
        }
        public void SetColor(int color) {
            SetColor(this.Zone, color);
        }
        public void SetColor(BiosData.KbdZone zone, int color) {
            if(GetColor(zone) != color) {
                this.ColorArray[(int) zone] = color;
                Update();
            }
        }
        public void SetColors(int[] color) {
            if(!Conv.ArraysEqual(this.ColorArray, color)) {
                this.ColorArray = color;
                Update();
            }
        }
        public void SetColors(int color) {
            SetColors(new int[] { color, color, color, color });
        }
        public void SetColors(BiosData.ColorTable colorTable) {
            int[] color = new int[4];
            for(int i = 0; i < 4; i++)
                color[i] = (int) colorTable.Zone[i].ValueReverse;
            SetColors(color);
        }
#endregion
#region Current Zone
        public BiosData.KbdZone GetZone() {
            return this.Zone;
        }
        public void SetZone(BiosData.KbdZone zone) {
            this.Zone = zone;
        }
        public BiosData.KbdZone SetZone(int x, int y) {
            int rx = 100 * x / this.Context.FormMain.PicKbd.Width;
            if(rx > 72)
                this.Zone = BiosData.KbdZone.Right;
            else if(rx > 33)
                this.Zone = BiosData.KbdZone.Middle;
            else {
                int ry = 100 * y / this.Context.FormMain.PicKbd.Height;
                if(ry > 66 || ry < 31)
                    this.Zone = BiosData.KbdZone.Left;
                else
                    this.Zone = BiosData.KbdZone.Wasd;
            }
            return this.Zone;
        }
#endregion
#region Hardware
        public void GetHw() {
            SetBacklight(Context.Op.Platform.System.GetKbdBacklight()
                == BiosData.Backlight.On ? true : false, true);
            SetColors(Context.Op.Platform.System.GetKbdColor());
        }
        public void SetHw() {
            Context.Op.Platform.System.SetKbdBacklight(this.IsBacklight);
            Context.Op.Platform.System.SetKbdColor(new BiosData.ColorTable(ColorArray, true));
        }
#endregion
#region Result
        public Bitmap GetImage() {
            return this.Image;
        }
        public string GetColorString(BiosData.KbdZone zone) {
            return Conv.GetColorString(ColorArray[(int) zone]);
        }
        public string GetParam() {
            return GetColorString(BiosData.KbdZone.Right)
                + ":" + GetColorString(BiosData.KbdZone.Middle)
                + ":" + GetColorString(BiosData.KbdZone.Left)
                + ":" + GetColorString(BiosData.KbdZone.Wasd);
        }
        public string GetPreset() {
            foreach(string name in Config.ColorPreset.Keys)
                if(ColorArray[0] == Config.ColorPreset[name].Zone[0].ValueReverse
                    && ColorArray[1] == Config.ColorPreset[name].Zone[1].ValueReverse
                    && ColorArray[2] == Config.ColorPreset[name].Zone[2].ValueReverse
                    && ColorArray[3] == Config.ColorPreset[name].Zone[3].ValueReverse)
                    return name;
            return "";
        }
#endregion
#region Update
        public void Update() {
            for(int i = 0; i < 4; i++)
                Map[i].NewColor = Color.FromArgb(this.IsBacklight ?
                    Conv.GetColorMaxAlpha(this.ColorArray[i])
                    : Config.GuiColorKbdBacklightOff);
            this.Attributes.SetRemapTable(Map, ColorAdjustType.Default);
            if(this.Image != null)
                this.Image.Dispose();
            this.Image = (Bitmap) this.Template.Clone();
            using(Graphics Canvas = Graphics.FromImage(this.Image)) {
                Canvas.DrawImage(
                    this.Image,
                    new Rectangle(0, 0, this.Template.Width, this.Template.Height),
                    0, 0, this.Template.Width, this.Template.Height,
                    GraphicsUnit.Pixel, Attributes);
                if(this.Context.FormMain != null)
                    this.Context.FormMain.PicKbd.Image = Image;
            }
            SetHw();
        }
        public int[] UpdateColorPicker(int[] currentColors) {
            int[] customColors = currentColors;
            customColors[0] = GetColorReverse(BiosData.KbdZone.Right);
            customColors[1] = GetColorReverse(BiosData.KbdZone.Middle);
            customColors[8] = GetColorReverse(BiosData.KbdZone.Left);
            customColors[9] = GetColorReverse(BiosData.KbdZone.Wasd);
            return customColors;
        }
#endregion
    }
}
