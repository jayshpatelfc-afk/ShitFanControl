using System;
using System.Drawing;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using OmenMon.External;
namespace OmenMon.Library {
    public static class GdiFont {
        private const Single DEFAULT_FONT_SIZE = 18;
        private static uint FontCount;
        private static PrivateFontCollection Data { get; set; }
        static GdiFont() {
            if(Data == null)
                Data = new PrivateFontCollection();
        }
#region Font Loading
        public static void Add(byte[] resource) {
            if(resource == null || resource.Length == 0)
                return;
            IntPtr pointer;
            uint fontCount = FontCount;
            pointer = Marshal.AllocCoTaskMem(resource.Length);
            Marshal.Copy(resource, 0, pointer, resource.Length);
            Gdi32.AddFontMemResourceEx(pointer, (uint) resource.Length, IntPtr.Zero, ref fontCount);
            Data.AddMemoryFont(pointer, resource.Length);
            FontCount += fontCount;
            Marshal.FreeCoTaskMem(pointer);
            pointer = IntPtr.Zero;
        }
#endregion
#region Font Retrieval
        public static FontFamily Get(int index) {
            if(Data == null || Data.Families.Length == 0)
                return FontFamily.GenericMonospace;
            return Data.Families[index];
        }
        public static Font Get(
            int index,
            Single size = DEFAULT_FONT_SIZE,
            FontStyle style = FontStyle.Regular,
            GraphicsUnit unit = GraphicsUnit.Pixel) {
            return new Font(Data.Families[index], size, style, unit);
        }
#endregion
    }
}
