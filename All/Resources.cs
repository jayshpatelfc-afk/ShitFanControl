using System;
using System.Drawing;

namespace OmenMon {
    public static class Resources {
        public static byte[] FigureFont {
            get { return new byte[0]; }
        }

        public static Icon Icon {
            get { return SystemIcons.Application; }
        }

        public static Icon IconTray {
            get { return SystemIcons.Application; }
        }

        public static Icon IconTrayOutline {
            get { return CreateOutlineIcon(); }
        }

        public static Bitmap Logo {
            get { return CreateBitmap(128, 128, Color.FromArgb(32, 32, 32)); }
        }

        public static Bitmap Keyboard {
            get { return CreateBitmap(256, 128, Color.FromArgb(48, 48, 48)); }
        }

        public static Bitmap KeyboardOff {
            get { return CreateBitmap(256, 128, Color.FromArgb(24, 24, 24)); }
        }

        private static Icon CreateOutlineIcon() {
            using(Bitmap bitmap = CreateBitmap(32, 32, Color.Transparent)) {
                using(Graphics graphics = Graphics.FromImage(bitmap)) {
                    graphics.DrawRectangle(Pens.White, 1, 1, 29, 29);
                }
                IntPtr handle = bitmap.GetHicon();
                try {
                    return Icon.FromHandle(handle);
                } finally {
                    DestroyIcon(handle);
                }
            }
        }

        private static Bitmap CreateBitmap(int width, int height, Color color) {
            Bitmap bitmap = new Bitmap(width, height);
            using(Graphics graphics = Graphics.FromImage(bitmap)) {
                graphics.Clear(color);
            }
            return bitmap;
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool DestroyIcon(System.IntPtr handle);
    }
}
